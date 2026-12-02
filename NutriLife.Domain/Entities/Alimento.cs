using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class Alimento
{
    public int Id { get; set; }
    [Required, MaxLength(150)] public string Nome { get; set; } = string.Empty;
    [Range(0, 1000)] public decimal EnergiaKcalPor100g { get; set; }
    public int? CategoriaAlimentoId { get; set; }
    public CategoriaAlimento? CategoriaAlimento { get; set; }
    [MaxLength(32)] public string? CodigoBarras { get; set; }
    public DateTimeOffset? ImportadoEmUtc { get; set; }
    public ICollection<AlimentoNutriente> Nutrientes { get; set; } = new List<AlimentoNutriente>();
    public decimal CalcularEnergia(decimal gramas)
    {
        if (gramas <= 0) throw new ArgumentOutOfRangeException(nameof(gramas));
        return EnergiaKcalPor100g * gramas / 100m;
    }
}
