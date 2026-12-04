using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NutriLife.Data.Context;
using NutriLife.Data.Identity;
using NutriLife.Web.Security;

namespace NutriLife.Web.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn, AppDbContext db) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !(await signIn.CheckPasswordSignInAsync(user, request.Senha, lockoutOnFailure: true)).Succeeded)
            return Unauthorized(new { mensagem = "Credenciais inválidas ou conta temporariamente bloqueada." });

        if (!user.Ativo)
            return StatusCode(StatusCodes.Status403Forbidden, new { mensagem = "Conta pendente de ativação. Aguarde a confirmação do pagamento pelo administrador." });

        var principal = await signIn.CreateUserPrincipalAsync(user);
        await HttpContext.SignInAsync(IdentityConstants.BearerScheme, principal);
        return new EmptyResult();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var pessoa = await db.Pessoas.AsNoTracking().SingleOrDefaultAsync(p => p.Id == user.PessoaId, ct);
        if (pessoa is null) return Unauthorized();
        return Ok(new { pessoa.Id, pessoa.Nome, pessoa.Email, perfis = await users.GetRolesAsync(user) });
    }

    // Verificação temporária de autorização; não conta como operação de negócio.
    [HttpGet("verificar-nutricionista")]
    [Authorize(Roles = Perfis.Nutricionista)]
    public IActionResult VerificarNutricionista() => Ok(new { autorizado = true });
}

public sealed record LoginRequest(
    [Required, EmailAddress, MaxLength(254)] string Email,
    [Required, MaxLength(256)] string Senha);
