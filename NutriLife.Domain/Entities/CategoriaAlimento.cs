using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class CategoriaAlimento { public int Id { get; set; } [Required, MaxLength(80)] public string Nome { get; set; } = ""; }
