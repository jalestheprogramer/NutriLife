using System.ComponentModel.DataAnnotations;
using System.Globalization;
using NutriLife.Domain.Entities;
using NutriLife.Web.DTOs;
using Xunit;

namespace NutriLife.Tests;

public sealed class ValidacaoDecimalTests
{
    [Theory]
    [InlineData("pt-BR", "0.01", true)]
    [InlineData("pt-BR", "150.25", true)]
    [InlineData("pt-BR", "10000", true)]
    [InlineData("pt-BR", "0.009", false)]
    [InlineData("pt-BR", "10000.01", false)]
    [InlineData("en-US", "0.01", true)]
    [InlineData("en-US", "150.25", true)]
    [InlineData("en-US", "10000", true)]
    [InlineData("en-US", "0.009", false)]
    [InlineData("en-US", "10000.01", false)]
    public void ValidaPorcaoIndependentementeDaCultura(string cultura, string valor, bool esperado)
    {
        var anterior = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultura);
            decimal gramas = decimal.Parse(valor, CultureInfo.InvariantCulture);
            var dto = new ItemRefeicaoRequest { AlimentoId = 1, Gramas = gramas };
            var entidade = new ItemRefeicao { AlimentoId = 1, Gramas = gramas };
            Assert.Equal(esperado, Validator.TryValidateProperty(gramas,
                new ValidationContext(dto) { MemberName = nameof(ItemRefeicaoRequest.Gramas) }, new List<ValidationResult>()));
            Assert.Equal(esperado, Validator.TryValidateProperty(gramas,
                new ValidationContext(entidade) { MemberName = nameof(ItemRefeicao.Gramas) }, new List<ValidationResult>()));
        }
        finally
        {
            CultureInfo.CurrentCulture = anterior;
        }
    }
}
