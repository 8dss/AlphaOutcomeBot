using System.Text.Json;
using AlphaOutcomeBot.Core.Entities;
using Microsoft.Extensions.Logging;

namespace AlphaOutcomeBot.Core.Services;

public class OracleConfig
{
    public string Type { get; set; } = "";
    public string CoinId { get; set; } = "";
    public decimal TargetPrice { get; set; }
    public string Condition { get; set; } = "above";
}

public interface IOracleService
{
    Task<OracleResult> CheckAsync(Market market);
}

public class OracleResult
{
    public bool Success { get; set; }
    public bool? YesWins { get; set; }
    public string? Error { get; set; }
    public decimal? CurrentPrice { get; set; }
}

public class CryptoOracleService : IOracleService
{
    private readonly HttpClient _http;
    private readonly ILogger<CryptoOracleService> _logger;

    public CryptoOracleService(HttpClient http, ILogger<CryptoOracleService> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<OracleResult> CheckAsync(Market market)
    {
        if (string.IsNullOrEmpty(market.OracleConfig))
            return new OracleResult { Success = false, Error = "No oracle config" };

        OracleConfig? cfg;
        try { cfg = JsonSerializer.Deserialize<OracleConfig>(market.OracleConfig); }
        catch { return new OracleResult { Success = false, Error = "Invalid oracle config" }; }

        if (cfg?.Type != "crypto_price" || string.IsNullOrEmpty(cfg.CoinId))
            return new OracleResult { Success = false, Error = "Unsupported oracle type" };

        try
        {
            var url = $"https://api.coingecko.com/api/v3/simple/price?ids={cfg.CoinId}&vs_currencies=usd";
            var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return new OracleResult { Success = false, Error = $"CoinGecko returned {response.StatusCode}" };

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var price = doc.RootElement.GetProperty(cfg.CoinId).GetProperty("usd").GetDecimal();

            var yesWins = cfg.Condition switch
            {
                "above" => price >= cfg.TargetPrice,
                "below" => price <= cfg.TargetPrice,
                _ => price >= cfg.TargetPrice
            };

            return new OracleResult
            {
                Success = true,
                YesWins = yesWins,
                CurrentPrice = price
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CoinGecko API error for {CoinId}", cfg.CoinId);
            return new OracleResult { Success = false, Error = ex.Message };
        }
    }
}
