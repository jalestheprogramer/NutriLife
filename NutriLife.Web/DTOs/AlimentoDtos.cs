using System.ComponentModel.DataAnnotations;
namespace NutriLife.Web.DTOs;

public sealed class AlimentoRequest
{
    [Required, StringLength(150)] public string Nome { get; set; } = "";
    [Required, Range(typeof(decimal), "0", "1000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal? EnergiaKcalPor100g { get; set; }
    [Range(typeof(decimal), "0", "100", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal? ProteinaGPor100g { get; set; }
    [Range(1, int.MaxValue)] public int? CategoriaAlimentoId { get; set; }
    [RegularExpression("^[0-9]{8,14}$")] public string? CodigoBarras { get; set; }
}
public sealed record AlimentoDto(int Id, string Nome, decimal EnergiaKcalPor100g,
    decimal? ProteinaGPor100g, int? CategoriaAlimentoId, string? CodigoBarras,
    string Origem, DateTimeOffset? ImportadoEmUtc);
public sealed record ProdutoExternoDto(string CodigoBarras, string Nome,
    decimal EnergiaKcalPor100g, decimal ProteinaGPor100g, string UnidadeEnergia,
    string UnidadeProteina, string BaseNutricional, string Origem, DateTimeOffset ConsultadoEmUtc);
