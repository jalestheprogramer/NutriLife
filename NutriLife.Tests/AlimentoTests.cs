using Xunit;
using NutriLife.Domain.Entities;
namespace NutriLife.Tests;
public class AlimentoTests
{
    [Theory]
    [InlineData(100, 130)]
    [InlineData(150, 195)]
    [InlineData(50, 65)]
    public void EnergiaProporcional(int gramas, int esperado)
    {
        var alimento = new Alimento { Nome = "Arroz", EnergiaKcalPor100g = 130m };
        Assert.Equal((decimal)esperado, alimento.CalcularEnergia(gramas));
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void RejeitaPorcaoInvalida(int gramas)
    {
        var alimento = new Alimento { Nome = "Arroz", EnergiaKcalPor100g = 130m };
        Assert.Throws<ArgumentOutOfRangeException>(() => alimento.CalcularEnergia(gramas));
    }
    [Fact]
    public void SomaDoisAlimentos()
    {
        var arroz = new Alimento { Nome = "Arroz", EnergiaKcalPor100g = 130m };
        var frango = new Alimento { Nome = "Frango", EnergiaKcalPor100g = 165m };
        Assert.Equal(360m, arroz.CalcularEnergia(150m) + frango.CalcularEnergia(100m));
    }
}
