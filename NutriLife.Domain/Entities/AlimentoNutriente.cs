using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class AlimentoNutriente { public int AlimentoId { get; set; } public Alimento Alimento { get; set; } = null!; public int NutrienteId { get; set; } public Nutriente Nutriente { get; set; } = null!; [Range(0,1000000)] public decimal ValorPor100g { get; set; } }
