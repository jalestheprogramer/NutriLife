using System.ComponentModel.DataAnnotations;

namespace NutriLife.Web.DTOs;

public sealed class PlanoRequest
{
    [Range(1, int.MaxValue)] public int? NutricionistaId { get; set; }
    [Range(1, int.MaxValue)] public int PacienteId { get; set; }
    [Required, StringLength(120)] public string Titulo { get; set; } = "";
    [Required] public DateOnly? Inicio { get; set; }
    [Required, MinLength(1), MaxLength(20)] public List<RefeicaoRequest> Refeicoes { get; set; } = [];
}
public sealed class RefeicaoRequest
{
    [Required, StringLength(80)] public string Nome { get; set; } = "";
    [Required, MinLength(1), MaxLength(50)] public List<ItemRefeicaoRequest> Itens { get; set; } = [];
}
public sealed class ItemRefeicaoRequest
{
    [Range(1, int.MaxValue)] public int AlimentoId { get; set; }
    [Range(typeof(decimal), "0.01", "10000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal Gramas { get; set; }
}
public sealed record ItemPlanoDto(int Id, int AlimentoId, string Nome, decimal Gramas,
    decimal EnergiaKcal, decimal? ProteinaG, string Origem, DateTimeOffset? ImportadoEmUtc);
public sealed record RefeicaoPlanoDto(int Id, string Nome, decimal EnergiaKcal, decimal? ProteinaG, IReadOnlyList<ItemPlanoDto> Itens);
public sealed record PlanoDto(int Id, int PacienteId, string Paciente, int NutricionistaId, string Nutricionista,
    string Titulo, DateOnly Inicio, decimal EnergiaKcal, decimal? ProteinaG, IReadOnlyList<RefeicaoPlanoDto> Refeicoes);
