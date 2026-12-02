using NutriLife.Domain.Entities;

namespace NutriLife.Domain.Services;

public sealed record TotalNutricional(decimal EnergiaKcal, decimal? ProteinaG);

public static class CalculoNutricional
{
    public static bool PorcaoValida(decimal gramas) => gramas >= 0.01m && gramas <= 10000m && decimal.Round(gramas, 4) == gramas;

    public static TotalNutricional CalcularItem(ItemRefeicao item)
    {
        if (!PorcaoValida(item.Gramas)) throw new ArgumentOutOfRangeException(nameof(item.Gramas));
        var alimento = item.Alimento;
        // O seed define o nutriente 1 como proteína em gramas.
        var proteina = alimento.Nutrientes.SingleOrDefault(n => n.NutrienteId == 1);
        return new(alimento.CalcularEnergia(item.Gramas), proteina is null ? null : proteina.ValorPor100g * item.Gramas / 100m);
    }

    public static TotalNutricional Somar(IEnumerable<TotalNutricional> totais)
    {
        decimal energia = 0, proteina = 0;
        bool completa = true;
        foreach (var total in totais)
        {
            energia += total.EnergiaKcal;
            if (total.ProteinaG is decimal p) proteina += p;
            else completa = false;
        }
        return new(energia, completa ? proteina : null);
    }
}
