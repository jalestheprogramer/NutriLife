using System.ComponentModel.DataAnnotations;
using NutriLife.Web.DTOs;
using Xunit;

namespace NutriLife.Tests;

public sealed class AcompanhamentoTests
{
    private static bool Valido(object dto) => Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true);

    [Theory]
    [InlineData(70, 175, true)]
    [InlineData(0, 175, false)]
    [InlineData(70, 251, false)]
    public void ValidaMedicao(int peso, int altura, bool esperado) => Assert.Equal(esperado, Valido(new MedicaoRequest { Data = new DateOnly(2026, 12, 1), PesoKg = peso, AlturaCm = altura }));

    [Theory]
    [InlineData(1, 80, true)]
    [InlineData(1, 0, false)]
    [InlineData(0, 80, false)]
    public void ValidaMeta(int nutriente, int valor, bool esperado) => Assert.Equal(esperado, Valido(new MetaRequest { NutrienteId = nutriente, ValorDiario = valor }));

    [Fact]
    public void RejeitaAvaliacaoVazia() => Assert.False(Valido(new AvaliacaoRequest { Observacoes = " " }));

    [Fact]
    public void RejeitaMedicaoSemData() => Assert.False(Valido(new MedicaoRequest { PesoKg = 70, AlturaCm = 175 }));
}
