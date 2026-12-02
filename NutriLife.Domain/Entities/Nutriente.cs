using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class Nutriente { public int Id { get; set; } [Required, MaxLength(80)] public string Nome { get; set; } = ""; [Required, MaxLength(12)] public string Unidade { get; set; } = "g"; }
