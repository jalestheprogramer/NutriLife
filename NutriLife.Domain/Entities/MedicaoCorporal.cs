using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class MedicaoCorporal { public int Id { get; set; } public int PacienteId { get; set; } public Paciente Paciente { get; set; } = null!; public DateOnly Data { get; set; } [Range(1,500)] public decimal PesoKg { get; set; } [Range(20,250)] public decimal AlturaCm { get; set; } }
