using System.ComponentModel.DataAnnotations;

namespace NutriLife.Web.DTOs;

public class DadosContaRequest
{
    [Required(ErrorMessage = "Informe o nome."), StringLength(120, ErrorMessage = "O nome deve ter até 120 caracteres.")] public string Nome { get; set; } = "";
    [Required(ErrorMessage = "Informe o e-mail."), EmailAddress(ErrorMessage = "Informe um e-mail válido."), StringLength(254, ErrorMessage = "O e-mail deve ter até 254 caracteres.")] public string Email { get; set; } = "";
    [StringLength(256, MinimumLength = 10, ErrorMessage = "A senha deve ter entre 10 e 256 caracteres.")] public string? Senha { get; set; }
    public DateOnly? Nascimento { get; set; }
    [StringLength(30, ErrorMessage = "O registro profissional deve ter até 30 caracteres.")] public string? RegistroProfissional { get; set; }
    [StringLength(80, ErrorMessage = "O setor deve ter até 80 caracteres.")] public string? Setor { get; set; }
}
public sealed class CriarContaRequest : DadosContaRequest
{
    [Required(ErrorMessage = "Selecione o perfil.")] public string Perfil { get; set; } = "";
}

public sealed class AtivacaoContaRequest
{
    [Required(ErrorMessage = "Informe se a conta deve ficar ativa ou pendente.")]
    public bool? Ativo { get; set; }
}
