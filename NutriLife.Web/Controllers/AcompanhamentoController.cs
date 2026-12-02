using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NutriLife.Data.Context;
using NutriLife.Data.Identity;
using NutriLife.Domain.Entities;
using NutriLife.Web.DTOs;
using NutriLife.Web.Security;

namespace NutriLife.Web.Controllers;

[ApiController]
[Route("api/pacientes/{pacienteId:int}/acompanhamento")]
[Authorize(Roles = Perfis.Nutricionista + "," + Perfis.Paciente + "," + Perfis.Administrador)]
public sealed class AcompanhamentoController(AppDbContext db, UserManager<ApplicationUser> users) : ControllerBase
{
    // Um plano do nutricionista estabelece o vínculo de acompanhamento nesta versão acadêmica.
    private async Task<bool> PodeAcessarAsync(int pacienteId, ApplicationUser user, CancellationToken ct)
    {
        if (User.IsInRole(Perfis.Administrador)) return await db.Pacientes.AnyAsync(p => p.Id == pacienteId, ct);
        if (User.IsInRole(Perfis.Nutricionista)) return await db.Planos.AnyAsync(p => p.PacienteId == pacienteId && p.NutricionistaId == user.PessoaId, ct);
        return user.PessoaId == pacienteId && await db.Pacientes.AnyAsync(p => p.Id == pacienteId, ct);
    }

    [HttpGet]
    public async Task<IActionResult> Obter(int pacienteId, CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        if (!await PodeAcessarAsync(pacienteId, user, ct)) return NotFound();
        var avaliacoes = db.Avaliacoes.AsNoTracking().Where(a => a.Consulta.PacienteId == pacienteId);
        if (User.IsInRole(Perfis.Nutricionista)) avaliacoes = avaliacoes.Where(a => a.Consulta.NutricionistaId == user.PessoaId);
        var listaAvaliacoes = await avaliacoes.OrderByDescending(a => a.Consulta.DataUtc).ThenByDescending(a => a.Id)
            .Select(a => new { a.Id, a.ConsultaId, a.Consulta.DataUtc, a.Consulta.NutricionistaId, a.Observacoes }).ToListAsync(ct);
        var medicoes = await db.Medicoes.AsNoTracking().Where(m => m.PacienteId == pacienteId)
            .OrderBy(m => m.Data).ThenBy(m => m.Id).Select(m => new { m.Id, m.Data, m.PesoKg, m.AlturaCm }).ToListAsync(ct);
        var metas = await db.Metas.AsNoTracking().Where(m => m.PacienteId == pacienteId)
            .OrderBy(m => m.Id).Select(m => new { m.Id, m.NutrienteId, Nutriente = m.Nutriente.Nome, Unidade = m.Nutriente.Unidade, m.ValorDiario }).ToListAsync(ct);
        return Ok(new { pacienteId, avaliacoes = listaAvaliacoes, medicoes, metas });
    }

    [HttpPost("avaliacoes")]
    [Authorize(Roles = Perfis.Nutricionista)]
    public async Task<IActionResult> RegistrarAvaliacao(int pacienteId, AvaliacaoRequest request, CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        if (!await PodeAcessarAsync(pacienteId, user, ct)) return NotFound();
        if (string.IsNullOrWhiteSpace(request.Observacoes)) return BadRequest(new { mensagem = "Informe as observações da avaliação." });
        var consulta = new Consulta { PacienteId = pacienteId, NutricionistaId = user.PessoaId, DataUtc = DateTime.UtcNow };
        var avaliacao = new AvaliacaoNutricional { Consulta = consulta, Observacoes = request.Observacoes.Trim() };
        db.Avaliacoes.Add(avaliacao);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Obter), new { pacienteId }, new { avaliacao.Id, avaliacao.ConsultaId, consulta.DataUtc, avaliacao.Observacoes });
    }

    [HttpPost("medicoes")]
    [Authorize(Roles = Perfis.Nutricionista)]
    public async Task<IActionResult> RegistrarMedicao(int pacienteId, MedicaoRequest request, CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        if (!await PodeAcessarAsync(pacienteId, user, ct)) return NotFound();
        if (request.Data is null || request.Data == DateOnly.MinValue || request.Data > DateOnly.FromDateTime(DateTime.UtcNow) ||
            decimal.Round(request.PesoKg, 4) != request.PesoKg || decimal.Round(request.AlturaCm, 4) != request.AlturaCm)
            return BadRequest(new { mensagem = "Informe data válida, não futura, e medidas com até quatro casas decimais." });
        var medicao = new MedicaoCorporal { PacienteId = pacienteId, Data = request.Data.Value, PesoKg = request.PesoKg, AlturaCm = request.AlturaCm };
        db.Medicoes.Add(medicao);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Obter), new { pacienteId }, new { medicao.Id, medicao.Data, medicao.PesoKg, medicao.AlturaCm });
    }

    [HttpPost("metas")]
    [Authorize(Roles = Perfis.Nutricionista)]
    public async Task<IActionResult> RegistrarMeta(int pacienteId, MetaRequest request, CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        if (!await PodeAcessarAsync(pacienteId, user, ct)) return NotFound();
        if (decimal.Round(request.ValorDiario, 4) != request.ValorDiario) return BadRequest(new { mensagem = "Use até quatro casas decimais." });
        var nutriente = await db.Nutrientes.AsNoTracking().SingleOrDefaultAsync(n => n.Id == request.NutrienteId, ct);
        if (nutriente is null) return BadRequest(new { mensagem = "Nutriente inexistente." });
        var meta = await db.Metas.Where(m => m.PacienteId == pacienteId && m.NutrienteId == nutriente.Id).OrderBy(m => m.Id).FirstOrDefaultAsync(ct);
        var nova = meta is null;
        if (meta is null) { meta = new MetaNutricional { PacienteId = pacienteId, NutrienteId = nutriente.Id }; db.Metas.Add(meta); }
        meta.ValorDiario = request.ValorDiario;
        await db.SaveChangesAsync(ct);
        var resposta = new { meta.Id, meta.NutrienteId, Nutriente = nutriente.Nome, Unidade = nutriente.Unidade, meta.ValorDiario };
        if (nova) return CreatedAtAction(nameof(Obter), new { pacienteId }, resposta);
        return Ok(resposta);
    }
}
