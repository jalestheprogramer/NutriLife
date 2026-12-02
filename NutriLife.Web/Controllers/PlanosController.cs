using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using NutriLife.Data.Context;
using NutriLife.Data.Identity;
using NutriLife.Domain.Entities;
using NutriLife.Domain.Services;
using NutriLife.Web.DTOs;
using NutriLife.Web.Security;

namespace NutriLife.Web.Controllers;

[ApiController]
[Route("api/planos")]
[Authorize(Roles = Perfis.Nutricionista + "," + Perfis.Paciente + "," + Perfis.Administrador)]
public sealed class PlanosController(AppDbContext db, UserManager<ApplicationUser> users) : ControllerBase
{
    // A identidade do nutricionista vem do token, nunca do corpo da requisição.
    [HttpPost]
    [Authorize(Roles = Perfis.Nutricionista)]
    public async Task<IActionResult> Criar(PlanoRequest request, CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var nutri = await db.Nutricionistas.SingleOrDefaultAsync(p => p.Id == user.PessoaId, ct);
        if (nutri is null) return Forbid();
        var paciente = await db.Pacientes.SingleOrDefaultAsync(p => p.Id == request.PacienteId, ct);
        if (paciente is null) return NotFound(new { mensagem = "Paciente inexistente." });
        if (string.IsNullOrWhiteSpace(request.Titulo) || request.Inicio is null || request.Inicio == DateOnly.MinValue ||
            request.Refeicoes is null || request.Refeicoes.Count == 0 ||
            request.Refeicoes.Any(r => r is null || string.IsNullOrWhiteSpace(r.Nome) || r.Itens is null || r.Itens.Count == 0 ||
                r.Itens.Any(i => i is null || !CalculoNutricional.PorcaoValida(i.Gramas))))
            return BadRequest(new { mensagem = "Informe título, data, refeições e porções válidas (0,01 a 10000 g; até 4 casas decimais)." });

        var ids = request.Refeicoes.SelectMany(r => r.Itens).Select(i => i.AlimentoId).Distinct().ToArray();
        var alimentos = await db.Alimentos.Include(a => a.Nutrientes).Where(a => ids.Contains(a.Id)).ToDictionaryAsync(a => a.Id, ct);
        if (alimentos.Count != ids.Length) return BadRequest(new { mensagem = "Um ou mais alimentos não existem." });

        var plano = new PlanoAlimentar { Titulo = request.Titulo.Trim(), Inicio = request.Inicio.Value,
            PacienteId = paciente.Id, Paciente = paciente, NutricionistaId = nutri.Id, Nutricionista = nutri };
        foreach (var entrada in request.Refeicoes)
        {
            var refeicao = new Refeicao { Nome = entrada.Nome.Trim(), PlanoAlimentar = plano };
            foreach (var item in entrada.Itens)
                refeicao.Itens.Add(new ItemRefeicao { AlimentoId = item.AlimentoId, Alimento = alimentos[item.AlimentoId], Gramas = item.Gramas, Refeicao = refeicao });
            plano.Refeicoes.Add(refeicao);
        }
        db.Planos.Add(plano);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is SqlException sql && sql.Number is 547 or 2601 or 2627)
        { return Conflict(new { mensagem = "Dados alterados durante o cadastro. Atualize os dados e tente novamente." }); }
        return CreatedAtAction(nameof(Obter), new { id = plano.Id }, Mapear(plano));
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var planos = await Visiveis(user.PessoaId).OrderByDescending(p => p.Inicio).ThenByDescending(p => p.Id).ToListAsync(ct);
        return Ok(planos.Select(Mapear).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Obter(int id, CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var plano = await Visiveis(user.PessoaId).SingleOrDefaultAsync(p => p.Id == id, ct);
        // Não revelar a existência de planos de outros usuários.
        return plano is null ? NotFound() : Ok(Mapear(plano));
    }

    private IQueryable<PlanoAlimentar> Visiveis(int pessoaId)
    {
        IQueryable<PlanoAlimentar> consulta = db.Planos.AsNoTracking();
        if (!User.IsInRole(Perfis.Administrador))
            consulta = User.IsInRole(Perfis.Nutricionista) ? consulta.Where(p => p.NutricionistaId == pessoaId)
                : consulta.Where(p => p.PacienteId == pessoaId);
        return consulta.Include(p => p.Paciente).Include(p => p.Nutricionista)
            .Include(p => p.Refeicoes).ThenInclude(r => r.Itens).ThenInclude(i => i.Alimento).ThenInclude(a => a.Nutrientes)
            .AsSplitQuery();
    }

    private static PlanoDto Mapear(PlanoAlimentar plano)
    {
        var refeicoes = plano.Refeicoes.OrderBy(r => r.Id).Select(r =>
        {
            var itens = r.Itens.OrderBy(i => i.Id).Select(i =>
            {
                var t = CalculoNutricional.CalcularItem(i);
                return new ItemPlanoDto(i.Id, i.AlimentoId, i.Alimento.Nome, i.Gramas, t.EnergiaKcal, t.ProteinaG,
                    i.Alimento.ImportadoEmUtc.HasValue ? "Open Food Facts" : "Cadastro local", i.Alimento.ImportadoEmUtc);
            }).ToList();
            var total = CalculoNutricional.Somar(itens.Select(i => new TotalNutricional(i.EnergiaKcal, i.ProteinaG)));
            return new RefeicaoPlanoDto(r.Id, r.Nome, total.EnergiaKcal, total.ProteinaG, itens);
        }).ToList();
        var totalPlano = CalculoNutricional.Somar(refeicoes.Select(r => new TotalNutricional(r.EnergiaKcal, r.ProteinaG)));
        return new(plano.Id, plano.PacienteId, plano.Paciente.Nome, plano.NutricionistaId, plano.Nutricionista.Nome,
            plano.Titulo, plano.Inicio, totalPlano.EnergiaKcal, totalPlano.ProteinaG, refeicoes);
    }
}
