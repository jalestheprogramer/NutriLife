using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class Alimento
{
    public int Id { get; set; }
    [Required, MaxLength(150)] public string Nome { get; set; } = string.Empty;
    [Range(0, 1000)] public decimal EnergiaKcalPor100g { get; set; }
    public decimal CalcularEnergia(decimal gramas)
    {
        if (gramas <= 0) throw new ArgumentOutOfRangeException(nameof(gramas));
        return EnergiaKcalPor100g * gramas / 100m;
    }
}
