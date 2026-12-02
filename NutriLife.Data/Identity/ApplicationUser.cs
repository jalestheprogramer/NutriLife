using Microsoft.AspNetCore.Identity;
using NutriLife.Domain.Entities;

namespace NutriLife.Data.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public int PessoaId { get; set; }
    public Pessoa Pessoa { get; set; } = null!;
}
