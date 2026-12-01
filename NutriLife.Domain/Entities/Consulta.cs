using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class Consulta { public int Id { get; set; } public int PacienteId { get; set; } public Paciente Paciente { get; set; } = null!; public int NutricionistaId { get; set; } public Nutricionista Nutricionista { get; set; } = null!; public DateTime DataUtc { get; set; } public AvaliacaoNutricional? Avaliacao { get; set; } }
