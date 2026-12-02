using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using NutriLife.Data.Context;
using NutriLife.Domain.Entities;
using NutriLife.Web.DTOs;
using NutriLife.Web.Security;
using NutriLife.Web.Services;

namespace NutriLife.Web.Controllers;

[ApiController]
[Route("api/alimentos")]
[Authorize(Roles = Perfis.Nutricionista + "," + Perfis.Administrador)]
public sealed class AlimentosController(AppDbContext db, OpenFoodFactsService off) : ControllerBase
{
    // ID 1 corresponde a Proteína (g), definido no seed InitialDomain.
    private const int ProteinaId = 1;
    private static IQueryable<AlimentoDto> Projetar(IQueryable<Alimento> consulta) => consulta.Select(a => new AlimentoDto(
        a.Id, a.Nome, a.EnergiaKcalPor100g,
        a.Nutrientes.Where(n => n.NutrienteId == ProteinaId).Select(n => (decimal?)n.ValorPor100g).FirstOrDefault(),
        a.CategoriaAlimentoId, a.CodigoBarras, a.ImportadoEmUtc != null ? "Open Food Facts" : "Cadastro local", a.ImportadoEmUtc));

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Listar(CancellationToken ct) => Ok(await Projetar(db.Alimentos.AsNoTracking().OrderBy(a => a.Nome)).ToListAsync(ct));

    [HttpGet("{id:int}"), AllowAnonymous]
    public async Task<IActionResult> Obter(int id, CancellationToken ct)
    {
        var a = await Projetar(db.Alimentos.AsNoTracking().Where(a => a.Id == id)).SingleOrDefaultAsync(ct);
        return a is null ? NotFound() : Ok(a);
    }

    [HttpGet("categorias"), AllowAnonymous]
    public async Task<IActionResult> Categorias(CancellationToken ct) => Ok(await db.Categorias.AsNoTracking()
        .OrderBy(c => c.Nome).Select(c => new { c.Id, c.Nome }).ToListAsync(ct));

    private async Task<string?> Validar(AlimentoRequest dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Nome)) return "Informe o nome do alimento.";
        if (dto.CategoriaAlimentoId is int categoria && !await db.Categorias.AnyAsync(c => c.Id == categoria, ct))
            return "Categoria inexistente.";
        return null;
    }
    private Task<bool> CodigoDuplicado(string? codigo, int? id, CancellationToken ct) => codigo is null
        ? Task.FromResult(false) : db.Alimentos.AnyAsync(a => a.CodigoBarras == codigo && a.Id != id, ct);

    private void Preencher(Alimento a, AlimentoRequest dto)
    {
        a.Nome = dto.Nome.Trim();
        a.EnergiaKcalPor100g = decimal.Round(dto.EnergiaKcalPor100g!.Value, 4);
        a.CategoriaAlimentoId = dto.CategoriaAlimentoId;
        a.CodigoBarras = string.IsNullOrWhiteSpace(dto.CodigoBarras) ? null : dto.CodigoBarras;
        a.ImportadoEmUtc = null; // Alteração manual não é mais uma cópia fiel da consulta externa.
        var p = a.Nutrientes.SingleOrDefault(n => n.NutrienteId == ProteinaId);
        if (dto.ProteinaGPor100g is decimal proteina)
        {
            if (p is null) a.Nutrientes.Add(new AlimentoNutriente { NutrienteId = ProteinaId, ValorPor100g = decimal.Round(proteina, 4) });
            else p.ValorPor100g = decimal.Round(proteina, 4);
        }
        else if (p is not null) db.AlimentosNutrientes.Remove(p);
    }
    private static bool ConflitoSql(DbUpdateException e) => e.InnerException is SqlException sql && sql.Number is 2601 or 2627 or 547;

    [HttpPost]
    public async Task<IActionResult> Criar(AlimentoRequest dto, CancellationToken ct)
    {
        if (await Validar(dto, ct) is string erro) return BadRequest(new { mensagem = erro });
        if (await CodigoDuplicado(dto.CodigoBarras, null, ct)) return Conflict(new { mensagem = "Código de barras já cadastrado." });
        var a = new Alimento(); Preencher(a, dto); db.Alimentos.Add(a);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (ConflitoSql(e)) { return Conflict(new { mensagem = "Conflito de cadastro. Verifique código e categoria." }); }
        return CreatedAtAction(nameof(Obter), new { id = a.Id }, await Projetar(db.Alimentos.AsNoTracking().Where(x => x.Id == a.Id)).SingleAsync(ct));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Atualizar(int id, AlimentoRequest dto, CancellationToken ct)
    {
        var a = await db.Alimentos.Include(x => x.Nutrientes).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) return NotFound();
        if (await db.ItensRefeicao.AnyAsync(i => i.AlimentoId == id, ct))
            return Conflict(new { mensagem = "Alimento usado em refeições; alterações bloqueadas para preservar os cálculos." });
        if (await Validar(dto, ct) is string erro) return BadRequest(new { mensagem = erro });
        if (await CodigoDuplicado(dto.CodigoBarras, id, ct)) return Conflict(new { mensagem = "Código de barras já cadastrado." });
        Preencher(a, dto);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (ConflitoSql(e)) { return Conflict(new { mensagem = "Conflito de atualização." }); }
        return Ok(await Projetar(db.Alimentos.AsNoTracking().Where(x => x.Id == id)).SingleAsync(ct));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id, CancellationToken ct)
    {
        var a = await db.Alimentos.Include(x => x.Nutrientes).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) return NotFound();
        if (await db.ItensRefeicao.AnyAsync(i => i.AlimentoId == id, ct))
            return Conflict(new { mensagem = "Alimento está vinculado a uma refeição." });
        db.AlimentosNutrientes.RemoveRange(a.Nutrientes); db.Alimentos.Remove(a);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (ConflitoSql(e)) { return Conflict(new { mensagem = "Alimento possui vínculos." }); }
        return NoContent();
    }

    [HttpGet("openfoodfacts/{codigo}")]
    public async Task<IActionResult> ConsultarExterno(string codigo, CancellationToken ct)
    {
        try { return Ok(await off.ConsultarAsync(codigo, ct)); }
        catch (IntegracaoException e) { return StatusCode(e.Status, new { mensagem = e.Message }); }
    }

    [HttpPost("importar/{codigo}")]
    public async Task<IActionResult> Importar(string codigo, CancellationToken ct)
    {
        if (!OpenFoodFactsService.CodigoValido(codigo)) return BadRequest(new { mensagem = "Informe um código de 8 a 14 dígitos." });
        if (await CodigoDuplicado(codigo, null, ct)) return Conflict(new { mensagem = "Código de barras já cadastrado." });
        ProdutoExternoDto produto;
        try { produto = await off.ConsultarAsync(codigo, ct); }
        catch (IntegracaoException e) { return StatusCode(e.Status, new { mensagem = e.Message }); }
        var a = new Alimento { Nome = produto.Nome, CodigoBarras = codigo,
            EnergiaKcalPor100g = produto.EnergiaKcalPor100g, ImportadoEmUtc = produto.ConsultadoEmUtc };
        a.Nutrientes.Add(new AlimentoNutriente { NutrienteId = ProteinaId, ValorPor100g = produto.ProteinaGPor100g });
        db.Alimentos.Add(a);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (ConflitoSql(e)) { return Conflict(new { mensagem = "Conflito de importação." }); }
        return CreatedAtAction(nameof(Obter), new { id = a.Id }, await Projetar(db.Alimentos.AsNoTracking().Where(x => x.Id == a.Id)).SingleAsync(ct));
    }
}
