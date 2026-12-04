using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using NutriLife.Data.Context;
using NutriLife.Data.Identity;
using NutriLife.Domain.Entities;
using NutriLife.Web.DTOs;
using NutriLife.Web.Security;

namespace NutriLife.Web.Controllers;

[ApiController, Route("api/contas"), Authorize(Roles = Perfis.Administrador)]
public sealed class ContasController(AppDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles) : ControllerBase
{
    [HttpPost("cadastro"), AllowAnonymous]
    public Task<IActionResult> Cadastro(DadosContaRequest dto, CancellationToken ct) => CriarInterno(dto, Perfis.Paciente, ct);

    [HttpPost]
    public Task<IActionResult> Criar(CriarContaRequest dto, CancellationToken ct) => CriarInterno(dto, dto.Perfil, ct);

    [HttpGet]
    public async Task<IActionResult> Listar(string? termo, int pagina = 1, int tamanho = 25, CancellationToken ct = default)
    {
        if (pagina is < 1 or > 10000 || tamanho is < 1 or > 50 || termo?.Length > 254) return BadRequest(new { mensagem = "Página, tamanho ou termo de busca inválido." });
        var q = db.Users.AsNoTracking().Include(u => u.Pessoa).AsQueryable();
        if (!string.IsNullOrWhiteSpace(termo)) { var t = termo.Trim(); q = q.Where(u => u.Pessoa.Nome.Contains(t) || u.Pessoa.Email.Contains(t)); }
        var lista = await q.OrderBy(u => u.Pessoa.Nome).ThenBy(u => u.Id).Skip((pagina - 1) * tamanho).Take(tamanho + 1).ToListAsync(ct);
        return Ok(new { pagina, temMais = lista.Count > tamanho, itens = lista.Take(tamanho).Select(Mapear) });
    }
    [HttpGet("nutricionistas")]
    public async Task<IActionResult> Nutricionistas(CancellationToken ct) => Ok(await db.Nutricionistas.AsNoTracking()
        .Where(p => db.Users.Any(u => u.PessoaId == p.Id && u.Ativo)).OrderBy(p => p.Nome).Select(p => new { p.Id, p.Nome }).ToListAsync(ct));

    [HttpPut("{id}")]
    public async Task<IActionResult> Editar(string id, DadosContaRequest dto, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var u = await users.Users.Include(x => x.Pessoa).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (u is null) return NotFound();
        var perfil = Perfil(u.Pessoa);
        var erro = Validar(dto, perfil, false);
        if (erro != null) return BadRequest(new { mensagem = erro });
        var email = dto.Email.Trim();
        if (await db.Pessoas.AnyAsync(p => p.Id != u.PessoaId && p.Email == email, ct)) return Conflict(new { mensagem = "E-mail indisponível." });
        Preencher(u.Pessoa, dto);
        u.Email = email; u.UserName = email; u.EmailConfirmed = true;
        try
        {
            var result = await users.UpdateAsync(u);
            if (!result.Succeeded) return Erros(result);
            if (!string.IsNullOrEmpty(dto.Senha))
            {
                if (await users.HasPasswordAsync(u)) { result = await users.RemovePasswordAsync(u); if (!result.Succeeded) return Erros(result); }
                result = await users.AddPasswordAsync(u, dto.Senha); if (!result.Succeeded) return Erros(result);
            }
            result = await users.UpdateSecurityStampAsync(u); if (!result.Succeeded) return Erros(result);
            await tx.CommitAsync(ct); return Ok(Mapear(u));
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException sql && sql.Number is 547 or 2601 or 2627)
        { return Conflict(new { mensagem = "Dados em conflito." }); }
    }

    [HttpPatch("{id}/ativacao")]
    public async Task<IActionResult> Ativar(string id, AtivacaoContaRequest dto, CancellationToken ct)
    {
        if (dto.Ativo is null) return BadRequest(new { mensagem = "Informe o estado da conta." });
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var u = await users.Users.Include(x => x.Pessoa).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (u is null) return NotFound(new { mensagem = "Conta não encontrada." });
        if (u.Pessoa is not Paciente) return BadRequest(new { mensagem = "A ativação após pagamento aplica-se somente a pacientes." });
        if (u.Ativo != dto.Ativo.Value)
        {
            u.Ativo = dto.Ativo.Value;
            // UpdateSecurityStampAsync também grava a alteração em Ativo via UserManager.
            var result = await users.UpdateSecurityStampAsync(u);
            if (!result.Succeeded) return Erros(result);
        }
        await tx.CommitAsync(ct);
        return Ok(Mapear(u));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Excluir(string id, CancellationToken ct)
    {
        if (users.GetUserId(User) == id) return BadRequest(new { mensagem = "Não é permitido excluir a própria conta." });
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var u = await users.Users.Include(x => x.Pessoa).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (u is null) return NotFound();
        if (await users.IsInRoleAsync(u, Perfis.Administrador) && (await users.GetUsersInRoleAsync(Perfis.Administrador)).Count <= 1)
            return Conflict(new { mensagem = "Mantenha pelo menos um administrador." });
        // Remove a credencial e os vínculos do Identity, não o prontuário histórico.
        var result = await users.DeleteAsync(u);
        if (!result.Succeeded) return Erros(result);
        await tx.CommitAsync(ct); return NoContent();
    }

    private async Task<IActionResult> CriarInterno(DadosContaRequest dto, string perfil, CancellationToken ct)
    {
        var erro = Validar(dto, perfil, true);
        if (erro != null) return BadRequest(new { mensagem = erro });
        if (!await roles.RoleExistsAsync(perfil)) return StatusCode(503, new { mensagem = "Perfis ainda não inicializados." });
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var email = dto.Email.Trim();
        if (await db.Pessoas.AnyAsync(p => p.Email == email, ct) || await users.FindByEmailAsync(email) != null)
            return Conflict(new { mensagem = "E-mail indisponível." });
        Pessoa pessoa = perfil switch { Perfis.Administrador => new Administrador(), Perfis.Nutricionista => new Nutricionista(), _ => new Paciente() };
        Preencher(pessoa, dto);
        db.Pessoas.Add(pessoa);
        try
        {
            await db.SaveChangesAsync(ct);
            var u = new ApplicationUser { PessoaId = pessoa.Id, UserName = email, Email = email, EmailConfirmed = true, LockoutEnabled = true, Ativo = perfil != Perfis.Paciente };
            var result = await users.CreateAsync(u, dto.Senha!); if (!result.Succeeded) return Erros(result);
            result = await users.AddToRoleAsync(u, perfil); if (!result.Succeeded) return Erros(result);
            await tx.CommitAsync(ct);
            u.Pessoa = pessoa;
            return StatusCode(201, Mapear(u));
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException sql && sql.Number is 547 or 2601 or 2627)
        { return Conflict(new { mensagem = "E-mail indisponível ou dados em conflito." }); }
    }
    private static string? Validar(DadosContaRequest dto, string perfil, bool criar)
    {
        if (string.IsNullOrWhiteSpace(dto.Nome) || (criar && string.IsNullOrWhiteSpace(dto.Senha))) return "Informe nome e senha.";
        if (string.IsNullOrWhiteSpace(dto.Email)) return "Informe um e-mail válido.";
        if (!string.IsNullOrEmpty(dto.Senha) && (dto.Senha.Length < 10 || !dto.Senha.Any(char.IsUpper) || !dto.Senha.Any(char.IsLower) || !dto.Senha.Any(char.IsDigit) || dto.Senha.All(char.IsLetterOrDigit)))
            return "A senha deve ter pelo menos 10 caracteres, com letra maiúscula, minúscula, número e símbolo.";
        if (perfil is not (Perfis.Administrador or Perfis.Nutricionista or Perfis.Paciente)) return "Perfil inválido.";
        if (perfil == Perfis.Paciente && (dto.Nascimento is null || dto.Nascimento == DateOnly.MinValue || dto.Nascimento > DateOnly.FromDateTime(DateTime.UtcNow))) return "Informe nascimento válido.";
        if (perfil == Perfis.Nutricionista && string.IsNullOrWhiteSpace(dto.RegistroProfissional)) return "Informe o registro profissional.";
        return null;
    }
    private static void Preencher(Pessoa p, DadosContaRequest dto)
    {
        p.Nome = dto.Nome.Trim(); p.Email = dto.Email.Trim();
        if (p is Paciente pa) pa.Nascimento = dto.Nascimento!.Value;
        if (p is Nutricionista n) n.RegistroProfissional = dto.RegistroProfissional!.Trim();
        if (p is Administrador a) a.Setor = dto.Setor?.Trim() ?? "";
    }
    private static string Perfil(Pessoa p) => p switch { Administrador => Perfis.Administrador, Nutricionista => Perfis.Nutricionista, _ => Perfis.Paciente };
    private static object Mapear(ApplicationUser u) => new { u.Id, u.PessoaId, u.Pessoa.Nome, u.Pessoa.Email, u.Ativo, perfil = Perfil(u.Pessoa), nascimento = (u.Pessoa as Paciente)?.Nascimento, registroProfissional = (u.Pessoa as Nutricionista)?.RegistroProfissional, setor = (u.Pessoa as Administrador)?.Setor };
    private IActionResult Erros(IdentityResult result)
    {
        if (result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
            return Conflict(new { mensagem = "E-mail já cadastrado ou indisponível." });
        if (result.Errors.Any(e => e.Code == "ConcurrencyFailure"))
            return Conflict(new { mensagem = "A conta foi alterada por outra operação. Atualize e tente novamente." });
        var mensagens = result.Errors.Select(e => e.Code switch
        {
            "PasswordTooShort" => "A senha deve ter pelo menos 10 caracteres.",
            "PasswordRequiresNonAlphanumeric" => "A senha deve conter um símbolo.",
            "PasswordRequiresDigit" => "A senha deve conter um número.",
            "PasswordRequiresUpper" => "A senha deve conter letra maiúscula.",
            "PasswordRequiresLower" => "A senha deve conter letra minúscula.",
            "InvalidEmail" or "InvalidUserName" => "E-mail inválido para cadastro.",
            _ => "Não foi possível validar a conta. Confira os dados e tente novamente."
        }).Distinct();
        return BadRequest(new { mensagem = string.Join(" ", mensagens) });
    }
}
