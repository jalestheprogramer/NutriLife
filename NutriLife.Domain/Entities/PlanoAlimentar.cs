using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class PlanoAlimentar { public int Id { get; set; } public int PacienteId { get; set; } public Paciente Paciente { get; set; } = null!; public int NutricionistaId { get; set; } public Nutricionista Nutricionista { get; set; } = null!; [Required, MaxLength(120)] public string Titulo { get; set; } = ""; public DateOnly Inicio { get; set; } public ICollection<Refeicao> Refeicoes { get; set; } = new List<Refeicao>(); }
