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
    [Authorize(Roles = Perfis.Nutricionista + "," + Perfis.Administrador)]
    public async Task<IActionResult> RegistrarAvaliacao(int pacienteId, AvaliacaoRequest request, CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        if (!await PodeAcessarAsync(pacienteId, user, ct)) return NotFound();
        if (string.IsNullOrWhiteSpace(request.Observacoes)) return BadRequest(new { mensagem = "Informe as observações da avaliação." });
        var nutriId = User.IsInRole(Perfis.Administrador) ? request.NutricionistaId : user.PessoaId;
        if (nutriId is null || !await db.Nutricionistas.AnyAsync(n => n.Id == nutriId, ct))
            return BadRequest(new { mensagem = "Selecione um nutricionista válido." });
        var consulta = new Consulta { PacienteId = pacienteId, NutricionistaId = nutriId.Value, DataUtc = DateTime.UtcNow };
        var avaliacao = new AvaliacaoNutricional { Consulta = consulta, Observacoes = request.Observacoes.Trim() };
        db.Avaliacoes.Add(avaliacao);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Obter), new { pacienteId }, new { avaliacao.Id, avaliacao.ConsultaId, consulta.DataUtc, avaliacao.Observacoes });
    }

    [HttpPost("medicoes")]
    [Authorize(Roles = Perfis.Nutricionista + "," + Perfis.Administrador)]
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
    [Authorize(Roles = Perfis.Nutricionista + "," + Perfis.Administrador)]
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
    // Administração dos registros já existentes; não altera o profissional autor.
    [HttpPut("avaliacoes/{id:int}")]
    [Authorize(Roles = Perfis.Administrador)]
    public async Task<IActionResult> EditarAvaliacao(int pacienteId, int id, AvaliacaoRequest dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Observacoes)) return BadRequest();
        var a = await db.Avaliacoes.SingleOrDefaultAsync(x => x.Id == id && x.Consulta.PacienteId == pacienteId, ct);
        if (a is null) return NotFound();
        a.Observacoes = dto.Observacoes.Trim(); await db.SaveChangesAsync(ct); return NoContent();
    }
    [HttpDelete("avaliacoes/{id:int}")]
    [Authorize(Roles = Perfis.Administrador)]
    public async Task<IActionResult> ExcluirAvaliacao(int pacienteId, int id, CancellationToken ct)
    {
        var a = await db.Avaliacoes.Include(x => x.Consulta).SingleOrDefaultAsync(x => x.Id == id && x.Consulta.PacienteId == pacienteId, ct);
        if (a is null) return NotFound();
        // Preserve a consulta histórica; somente a avaliação foi selecionada.
        db.Avaliacoes.Remove(a); await db.SaveChangesAsync(ct); return NoContent();
    }
    [HttpPut("medicoes/{id:int}")]
    [Authorize(Roles = Perfis.Administrador)]
    public async Task<IActionResult> EditarMedicao(int pacienteId, int id, MedicaoRequest dto, CancellationToken ct)
    {
        if (dto.Data is null || dto.Data == DateOnly.MinValue || dto.Data > DateOnly.FromDateTime(DateTime.UtcNow) || decimal.Round(dto.PesoKg, 4) != dto.PesoKg || decimal.Round(dto.AlturaCm, 4) != dto.AlturaCm) return BadRequest();
        var m = await db.Medicoes.SingleOrDefaultAsync(x => x.Id == id && x.PacienteId == pacienteId, ct);
        if (m is null) return NotFound();
        m.Data = dto.Data.Value; m.PesoKg = dto.PesoKg; m.AlturaCm = dto.AlturaCm; await db.SaveChangesAsync(ct); return NoContent();
    }
    [HttpDelete("medicoes/{id:int}")]
    [Authorize(Roles = Perfis.Administrador)]
    public async Task<IActionResult> ExcluirMedicao(int pacienteId, int id, CancellationToken ct)
    {
        var m = await db.Medicoes.SingleOrDefaultAsync(x => x.Id == id && x.PacienteId == pacienteId, ct);
        if (m is null) return NotFound();
        db.Medicoes.Remove(m); await db.SaveChangesAsync(ct); return NoContent();
    }
    [HttpPut("metas/{id:int}")]
    [Authorize(Roles = Perfis.Administrador)]
    public async Task<IActionResult> EditarMeta(int pacienteId, int id, MetaRequest dto, CancellationToken ct)
    {
        if (decimal.Round(dto.ValorDiario, 4) != dto.ValorDiario) return BadRequest();
        var m = await db.Metas.SingleOrDefaultAsync(x => x.Id == id && x.PacienteId == pacienteId, ct);
        if (m is null) return NotFound();
        if (m.NutrienteId != dto.NutrienteId) return BadRequest(new { mensagem = "Não altere o nutriente da meta existente." });
        m.ValorDiario = dto.ValorDiario; await db.SaveChangesAsync(ct); return NoContent();
    }
    [HttpDelete("metas/{id:int}")]
    [Authorize(Roles = Perfis.Administrador)]
    public async Task<IActionResult> ExcluirMeta(int pacienteId, int id, CancellationToken ct)
    {
        var m = await db.Metas.SingleOrDefaultAsync(x => x.Id == id && x.PacienteId == pacienteId, ct);
        if (m is null) return NotFound();
        db.Metas.Remove(m); await db.SaveChangesAsync(ct); return NoContent();
    }
}
