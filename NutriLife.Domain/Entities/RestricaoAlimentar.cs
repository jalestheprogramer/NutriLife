using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class RestricaoAlimentar { public int Id { get; set; } [Required, MaxLength(100)] public string Nome { get; set; } = ""; }
