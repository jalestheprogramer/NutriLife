using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class AvaliacaoNutricional { public int Id { get; set; } public int ConsultaId { get; set; } public Consulta Consulta { get; set; } = null!; [MaxLength(1000)] public string Observacoes { get; set; } = ""; }
