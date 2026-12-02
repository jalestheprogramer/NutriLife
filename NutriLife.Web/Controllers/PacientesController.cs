using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NutriLife.Data.Context;
using NutriLife.Web.Security;

namespace NutriLife.Web.Controllers;

[ApiController]
[Route("api/pacientes")]
[Authorize(Roles = Perfis.Nutricionista + "," + Perfis.Administrador)]
public sealed class PacientesController(AppDbContext db) : ControllerBase
{
    // Catálogo de pacientes fictícios da clínica acadêmica.
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) => Ok(await db.Pacientes.AsNoTracking()
        .OrderBy(p => p.Nome).Select(p => new { p.Id, p.Nome }).ToListAsync(ct));
}
