using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public abstract class Pessoa { public int Id { get; set; } [Required, MaxLength(120)] public string Nome { get; set; } = ""; [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = ""; }
