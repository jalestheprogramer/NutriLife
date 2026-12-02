using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class ItemRefeicao { public int Id { get; set; } public int RefeicaoId { get; set; } public Refeicao Refeicao { get; set; } = null!; public int AlimentoId { get; set; } public Alimento Alimento { get; set; } = null!; [Range(typeof(decimal), "0.01", "10000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal Gramas { get; set; } }
