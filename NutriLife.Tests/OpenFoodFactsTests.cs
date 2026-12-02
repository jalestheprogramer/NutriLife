using System.Net;
using System.Text;
using NutriLife.Web.Services;
using Xunit;

namespace NutriLife.Tests;
public class OpenFoodFactsTests
{
    private const string Codigo = "3017620422003";
    private const string Produto = """
        {"status":1,"product":{"product_name":"Produto fictício","nutrition_data_per":"100g","product_quantity_unit":"g","nutriments":{"energy-kcal_100g":530,"proteins_100g":6.5}}}
        """;
    private sealed class Handler(HttpStatusCode status, string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
    }
    private static HttpClient Cliente(HttpStatusCode status, string json) => new(new Handler(status, json))
        { BaseAddress = new Uri("https://example.test/") };

    [Fact]
    public async Task RetornaValoresEUnidades()
    {
        using var http = Cliente(HttpStatusCode.OK, Produto);
        var resultado = await new OpenFoodFactsService(http).ConsultarAsync(Codigo);
        Assert.Equal(530m, resultado.EnergiaKcalPor100g);
        Assert.Equal(6.5m, resultado.ProteinaGPor100g);
        Assert.Equal("kcal", resultado.UnidadeEnergia);
        Assert.Equal("g", resultado.UnidadeProteina);
        Assert.Equal("100 g", resultado.BaseNutricional);
    }
    [Fact]
    public async Task RejeitaCodigoInvalido()
    {
        using var http = Cliente(HttpStatusCode.OK, Produto);
        var erro = await Assert.ThrowsAsync<IntegracaoException>(() => new OpenFoodFactsService(http).ConsultarAsync("abc"));
        Assert.Equal(400, erro.Status);
    }
    [Fact]
    public async Task TrataProdutoNaoEncontrado()
    {
        using var http = Cliente(HttpStatusCode.OK, "{\"status\":0}");
        var erro = await Assert.ThrowsAsync<IntegracaoException>(() => new OpenFoodFactsService(http).ConsultarAsync(Codigo));
        Assert.Equal(404, erro.Status);
    }
    [Fact]
    public async Task TrataIndisponibilidade()
    {
        using var http = Cliente(HttpStatusCode.ServiceUnavailable, "{}");
        var erro = await Assert.ThrowsAsync<IntegracaoException>(() => new OpenFoodFactsService(http).ConsultarAsync(Codigo));
        Assert.Equal(503, erro.Status);
    }
    [Fact]
    public async Task RejeitaBaseEmVolume()
    {
        using var http = Cliente(HttpStatusCode.OK, Produto.Replace("\"product_quantity_unit\":\"g\"", "\"product_quantity_unit\":\"ml\""));
        var erro = await Assert.ThrowsAsync<IntegracaoException>(() => new OpenFoodFactsService(http).ConsultarAsync(Codigo));
        Assert.Equal(422, erro.Status);
    }
    [Fact]
    public async Task AceitaQuantidadeEmGramasSemUnidadeEstruturada()
    {
        using var http = Cliente(HttpStatusCode.OK, Produto.Replace("\"product_quantity_unit\":\"g\"", "\"quantity\":\"400g\""));
        var resultado = await new OpenFoodFactsService(http).ConsultarAsync(Codigo);
        Assert.Equal(530m, resultado.EnergiaKcalPor100g);
        Assert.Equal("100 g", resultado.BaseNutricional);
    }
    [Fact]
    public async Task RejeitaQuantidadeEmMililitrosSemUnidadeEstruturada()
    {
        using var http = Cliente(HttpStatusCode.OK, Produto.Replace("\"product_quantity_unit\":\"g\"", "\"quantity\":\"400 ml\""));
        var erro = await Assert.ThrowsAsync<IntegracaoException>(() => new OpenFoodFactsService(http).ConsultarAsync(Codigo));
        Assert.Equal(422, erro.Status);
    }
    [Fact]
    public async Task RejeitaQuantidadeSemUnidadeConfirmada()
    {
        using var http = Cliente(HttpStatusCode.OK, Produto.Replace("\"product_quantity_unit\":\"g\"", "\"quantity\":\"400\""));
        var erro = await Assert.ThrowsAsync<IntegracaoException>(() => new OpenFoodFactsService(http).ConsultarAsync(Codigo));
        Assert.Equal(422, erro.Status);
    }
    [Fact]
    public async Task RejeitaProteinaAusente()
    {
        using var http = Cliente(HttpStatusCode.OK, Produto.Replace(",\"proteins_100g\":6.5", ""));
        var erro = await Assert.ThrowsAsync<IntegracaoException>(() => new OpenFoodFactsService(http).ConsultarAsync(Codigo));
        Assert.Equal(422, erro.Status);
    }
}
