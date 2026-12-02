using System.Net.Http.Json;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using NutriLife.Web.DTOs;

namespace NutriLife.Web.Services;

public sealed class IntegracaoException(int status, string mensagem) : Exception(mensagem)
{
    public int Status { get; } = status;
}

public sealed class OpenFoodFactsService(HttpClient http)
{
    // Limite compartilhado por processo, abaixo do limite publicado de 15 consultas/minuto/IP.
    private static readonly System.Threading.RateLimiting.FixedWindowRateLimiter Limite = new(
        new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
        {
            PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0,
            AutoReplenishment = true
        });

    public static bool CodigoValido(string codigo) => codigo.Length is >= 8 and <= 14
        && codigo.All(c => c is >= '0' and <= '9');

    public async Task<ProdutoExternoDto> ConsultarAsync(string codigo, CancellationToken ct = default)
    {
        if (!CodigoValido(codigo)) throw new IntegracaoException(400, "Informe um código de 8 a 14 dígitos.");
        using var lease = Limite.AttemptAcquire();
        if (!lease.IsAcquired) throw new IntegracaoException(429, "Limite local de consultas atingido. Tente novamente em um minuto.");
        try
        {
            using var response = await http.GetAsync($"api/v2/product/{codigo}.json?fields=product_name,nutriments,nutrition_data_per,product_quantity_unit,quantity", ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new IntegracaoException(404, "Produto não encontrado no Open Food Facts.");
            if (!response.IsSuccessStatusCode)
                throw new IntegracaoException(503, "Open Food Facts temporariamente indisponível. Tente novamente mais tarde.");
            var dto = await response.Content.ReadFromJsonAsync<OffResposta>(cancellationToken: ct);
            if (dto?.Status == 0) throw new IntegracaoException(404, "Produto não encontrado no Open Food Facts.");
            if (dto?.Status != 1 || dto.Produto is null)
                throw new IntegracaoException(502, "Resposta inesperada do Open Food Facts.");
            var p = dto.Produto;
            // O sufixo _100g também pode significar 100 ml para líquidos.
            // Usar a unidade estruturada quando disponível; caso ausente,
            // aceitar apenas quantidade de embalagem inequivocamente em massa.
            if (!BaseEmMassa(p) || p.BaseNutricional?.Trim() != "100g")
                throw new IntegracaoException(422, "Base por 100 g não confirmada. Cadastre manualmente após verificar o rótulo.");
            if (string.IsNullOrWhiteSpace(p.Nome) || p.Nome.Trim().Length > 150 ||
                p.Nutrientes?.Energia is not decimal energia || energia < 0 || energia > 1000 ||
                p.Nutrientes.Proteina is not decimal proteina || proteina < 0 || proteina > 100)
                throw new IntegracaoException(422, "Produto sem nome, energia ou proteína válidos por 100 g.");
            return new(codigo, p.Nome.Trim(), decimal.Round(energia, 4), decimal.Round(proteina, 4),
                "kcal", "g", "100 g", "Open Food Facts", DateTimeOffset.UtcNow);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        { throw new IntegracaoException(503, "Tempo limite de consulta ao Open Food Facts excedido."); }
        catch (HttpRequestException)
        { throw new IntegracaoException(503, "Não foi possível conectar ao Open Food Facts."); }
        catch (JsonException)
        { throw new IntegracaoException(502, "Open Food Facts retornou dados inválidos."); }
        catch (NotSupportedException)
        { throw new IntegracaoException(502, "Formato de resposta externa não suportado."); }
    }

    private static bool BaseEmMassa(OffProduto p)
    {
        var unidade = p.UnidadeQuantidade?.Trim().ToLowerInvariant();
        var quantidade = p.Quantidade?.Trim() ?? string.Empty;
        // Rejeitar evidência explícita de volume, inclusive dados contraditórios.
        if (System.Text.RegularExpressions.Regex.IsMatch(quantidade,
            @"\d\s*(?:ml|cl|dl|l|fl\s*oz)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            return false;
        if (!string.IsNullOrEmpty(unidade)) return unidade is "g" or "kg";
        return System.Text.RegularExpressions.Regex.IsMatch(quantidade,
            @"^\d+(?:[.,]\d+)?\s*(?:g|kg)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }

    private sealed class OffResposta
    {
        public OffResposta() { }
        [JsonPropertyName("status")] public int? Status { get; set; }
        [JsonPropertyName("product")] public OffProduto? Produto { get; set; }
    }
    private sealed class OffProduto
    {
        public OffProduto() { }
        [JsonPropertyName("product_name")] public string? Nome { get; set; }
        [JsonPropertyName("product_quantity_unit")] public string? UnidadeQuantidade { get; set; }
        [JsonPropertyName("quantity")] public string? Quantidade { get; set; }
        [JsonPropertyName("nutrition_data_per")] public string? BaseNutricional { get; set; }
        [JsonPropertyName("nutriments")] public OffNutrientes? Nutrientes { get; set; }
    }
    private sealed class OffNutrientes
    {
        public OffNutrientes() { }
        [JsonPropertyName("energy-kcal_100g"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal? Energia { get; set; }
        [JsonPropertyName("proteins_100g"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal? Proteina { get; set; }
    }
}
