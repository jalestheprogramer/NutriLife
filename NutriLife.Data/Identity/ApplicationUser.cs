using Microsoft.AspNetCore.Identity;
using NutriLife.Domain.Entities;

namespace NutriLife.Data.Identity;

public sealed class ApplicationUser : IdentityUser
{
    // A ativação comercial não é a confirmação de e-mail nem o bloqueio por tentativas.
    public bool Ativo { get; set; } = true;
    public int PessoaId { get; set; }
    public Pessoa Pessoa { get; set; } = null!;
}
