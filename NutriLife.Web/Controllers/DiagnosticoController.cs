using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NutriLife.Data.Context;
namespace NutriLife.Web.Controllers;
[ApiController]
[Route("api/diagnostico")]
public class DiagnosticoController(AppDbContext db) : ControllerBase
{
    [HttpGet] public IActionResult Get() => Ok(new { status = "ok", aplicacao = "NutriLife" });
    [HttpGet("banco")] public async Task<IActionResult> Banco(CancellationToken ct)
    {
        if (!HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment()) return NotFound();
        return await db.Database.CanConnectAsync(ct) ? Ok(new { status = "conectado" }) : StatusCode(503, new { status = "indisponivel", mensagem = "Verifique o SQL Server e aplique as migrations." });
    }
}
