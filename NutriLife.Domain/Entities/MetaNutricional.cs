using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class MetaNutricional { public int Id { get; set; } public int PacienteId { get; set; } public Paciente Paciente { get; set; } = null!; public int NutrienteId { get; set; } public Nutriente Nutriente { get; set; } = null!; [Range(0,1000000)] public decimal ValorDiario { get; set; } }
