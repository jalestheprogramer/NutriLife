using System.ComponentModel.DataAnnotations;

namespace NutriLife.Web.DTOs;

public sealed class AvaliacaoRequest
{
    [Range(1, int.MaxValue)] public int? NutricionistaId { get; set; }
    [Required, StringLength(1000)] public string Observacoes { get; set; } = "";
}
public sealed class MedicaoRequest
{
    [Required] public DateOnly? Data { get; set; }
    [Range(typeof(decimal), "1", "500", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal PesoKg { get; set; }
    [Range(typeof(decimal), "20", "250", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal AlturaCm { get; set; }
}
public sealed class MetaRequest
{
    [Range(1, int.MaxValue)] public int NutrienteId { get; set; }
    [Range(typeof(decimal), "0.0001", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal ValorDiario { get; set; }
}
