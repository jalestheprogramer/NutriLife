using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class Nutricionista : Pessoa { [Required, MaxLength(30)] public string RegistroProfissional { get; set; } = ""; }
