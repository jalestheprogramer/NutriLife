using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using NutriLife.Data.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NutriLife.Data.Context;
using NutriLife.Web.Security;

namespace NutriLife.Web.Controllers;

[ApiController]
[Route("api/pacientes")]
[Authorize(Roles = Perfis.Nutricionista + "," + Perfis.Administrador)]
public sealed class PacientesController(AppDbContext db, UserManager<ApplicationUser> users) : ControllerBase
{
    // Catálogo de pacientes fictícios da clínica acadêmica.
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) => Ok(await db.Pacientes.AsNoTracking()
        .Where(p => User.IsInRole(Perfis.Administrador) || db.Users.Any(u => u.PessoaId == p.Id && u.Ativo))
        .OrderBy(p => p.Nome).Select(p => new { p.Id, p.Nome }).ToListAsync(ct));
    // Busca paginada no SQL Server; a rota de listagem anterior permanece compatível.
    [HttpGet("pesquisa")]
    public async Task<IActionResult> Pesquisar([FromQuery] string? termo = null,
        [FromQuery] int pagina = 1, [FromQuery] int tamanho = 25,
        [FromQuery] bool somenteComPlano = false, CancellationToken ct = default)
    {
        termo = termo?.Trim();
        if (pagina is < 1 or > 10000 || tamanho is < 1 or > 50 || termo?.Length > 120)
            return BadRequest(new { mensagem = "Página, tamanho ou termo inválido." });
        var consulta = db.Pacientes.AsNoTracking();
        if (!User.IsInRole(Perfis.Administrador))
            consulta = consulta.Where(p => db.Users.Any(u => u.PessoaId == p.Id && u.Ativo));
        if (somenteComPlano && !User.IsInRole(Perfis.Administrador))
        {
            var user = await users.GetUserAsync(User);
            if (user is null) return Unauthorized();
            consulta = consulta.Where(p => db.Planos.Any(x => x.PacienteId == p.Id && x.NutricionistaId == user.PessoaId));
        }
        if (!string.IsNullOrEmpty(termo))
        {
            if (int.TryParse(termo, out var id)) consulta = consulta.Where(p => p.Id == id || p.Nome.Contains(termo));
            else consulta = consulta.Where(p => p.Nome.Contains(termo));
        }
        var itens = await consulta.OrderBy(p => p.Nome).ThenBy(p => p.Id)
            .Skip((pagina - 1) * tamanho).Take(tamanho + 1)
            .Select(p => new { p.Id, p.Nome }).ToListAsync(ct);
        return Ok(new { pagina, tamanho, temMais = itens.Count > tamanho, itens = itens.Take(tamanho).ToArray() });
    }
}
