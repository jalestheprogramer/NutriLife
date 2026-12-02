using NutriLife.Domain.Entities;
using NutriLife.Domain.Services;
using Xunit;

namespace NutriLife.Tests;

public class CalculoNutricionalTests
{
    private static ItemRefeicao Item(decimal kcal, decimal? proteina, decimal gramas)
    {
        var alimento = new Alimento { EnergiaKcalPor100g = kcal };
        if (proteina.HasValue) alimento.Nutrientes.Add(new AlimentoNutriente { NutrienteId = 1, ValorPor100g = proteina.Value });
        return new ItemRefeicao { Alimento = alimento, Gramas = gramas };
    }
    [Fact] public void DoisAlimentos() {
        var t = CalculoNutricional.Somar(new[] { CalculoNutricional.CalcularItem(Item(130, 2.7m, 150)), CalculoNutricional.CalcularItem(Item(165, 31, 100)) });
        Assert.Equal(360m, t.EnergiaKcal); Assert.Equal<decimal?>(35.05m, t.ProteinaG);
    }
    [Fact] public void PorcaoFracionaria() {
        var t = CalculoNutricional.CalcularItem(Item(200, 8, 12.5m));
        Assert.Equal(25m, t.EnergiaKcal); Assert.Equal<decimal?>(1m, t.ProteinaG);
    }
    [Fact] public void ProteinaDesconhecidaNaoViraZero() {
        var t = CalculoNutricional.Somar(new[] { CalculoNutricional.CalcularItem(Item(130, null, 100)), CalculoNutricional.CalcularItem(Item(165, 31, 100)) });
        Assert.Equal(295m, t.EnergiaKcal); Assert.Null(t.ProteinaG);
    }
    [Fact] public void ProteinaZeroConhecida() => Assert.Equal<decimal?>(0m, CalculoNutricional.CalcularItem(Item(100, 0, 100)).ProteinaG);
    [Theory]
    [InlineData(0)] [InlineData(-1)] [InlineData(10001)]
    public void RejeitaPorcaoInvalida(int g) => Assert.Throws<ArgumentOutOfRangeException>(() => CalculoNutricional.CalcularItem(Item(100, 5, g)));
    [Fact] public void RejeitaPrecisaoExcessiva() => Assert.False(CalculoNutricional.PorcaoValida(1.00001m));
}
