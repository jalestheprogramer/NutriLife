using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NutriLife.Data.Context;
using NutriLife.Data.Identity;
using NutriLife.Domain.Entities;

namespace NutriLife.Web.Security;

public static class IdentitySeed
{
    public static async Task ExecutarAsync(IServiceProvider services, string senha)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await using var transaction = await db.Database.BeginTransactionAsync();

        foreach (var perfil in new[] { Perfis.Administrador, Perfis.Nutricionista, Perfis.Paciente })
            if (!await roles.RoleExistsAsync(perfil))
                Verificar(await roles.CreateAsync(new IdentityRole(perfil)));

        // O seed não recria contas excluídas ou com e-mail alterado.
        if (!await db.Pessoas.AnyAsync())
        {
        await CriarAsync(new Administrador { Nome = "Admin Demonstração", Email = "admin@nutrilife.test", Setor = "Gestão" }, Perfis.Administrador);
        await CriarAsync(new Nutricionista { Nome = "Nutricionista Demonstração", Email = "nutri@nutrilife.test", RegistroProfissional = "CRN-FICTICIO-001" }, Perfis.Nutricionista);
        await CriarAsync(new Paciente { Nome = "Paciente Demonstração", Email = "paciente@nutrilife.test", Nascimento = new DateOnly(2000, 1, 1) }, Perfis.Paciente);
        }
        await transaction.CommitAsync();

        async Task CriarAsync(Pessoa modelo, string perfil)
        {
            var pessoa = await db.Pessoas.SingleOrDefaultAsync(p => p.Email == modelo.Email);
            if (pessoa is null)
            {
                pessoa = modelo;
                db.Pessoas.Add(pessoa);
                await db.SaveChangesAsync();
            }
            if (pessoa.GetType() != modelo.GetType())
                throw new InvalidOperationException("Perfil de demonstração incompatível.");

            var user = await users.FindByEmailAsync(modelo.Email);
            if (user is null)
            {
                user = new ApplicationUser { UserName = modelo.Email, Email = modelo.Email,
                    EmailConfirmed = true, PessoaId = pessoa.Id, LockoutEnabled = true };
                Verificar(await users.CreateAsync(user, senha));
            }
            if (user.PessoaId != pessoa.Id)
                throw new InvalidOperationException("Vínculo de usuário de demonstração incompatível.");
            if (!await users.IsInRoleAsync(user, perfil))
                Verificar(await users.AddToRoleAsync(user, perfil));
        }
    }

    private static void Verificar(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
