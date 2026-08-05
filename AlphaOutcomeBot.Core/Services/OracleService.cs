using System.Globalization;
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
    public string? Evidence { get; set; }
}

public class CryptoOracleService : IOracleService
{
    private readonly HttpClient _http;
    private readonly ILogger<CryptoOracleService> _logger;

    private static readonly Dictionary<string, string> SymbolMap = new()
    {
        ["bitcoin"] = "BTCUSDT",
        ["ethereum"] = "ETHUSDT",
        ["solana"] = "SOLUSDT",
        ["cardano"] = "ADAUSDT",
        ["ripple"] = "XRPUSDT",
        ["dogecoin"] = "DOGEUSDT",
        ["binancecoin"] = "BNBUSDT",
        ["tron"] = "TRXUSDT",
        ["litecoin"] = "LTCUSDT",
        ["polkadot"] = "DOTUSDT",
        ["avalanche-2"] = "AVAXUSDT",
        ["chainlink"] = "LINKUSDT",
        ["polygon"] = "MATICUSDT",
        ["shiba-inu"] = "SHIBUSDT",
        ["the-open-network"] = "TONUSDT",
        ["uniswap"] = "UNIUSDT",
        ["stellar"] = "XLMUSDT",
        ["cosmos"] = "ATOMUSDT",
        ["monero"] = "XMRUSDT",
        ["near"] = "NEARUSDT",
        ["sui"] = "SUIUSDT",
        ["aptos"] = "APTUSDT",
        ["arbitrum"] = "ARBUSDT",
        ["optimism"] = "OPUSDT",
        ["filecoin"] = "FILUSDT",
        ["injective-protocol"] = "INJUSDT",
        ["pyth-network"] = "PYTHUSDT",
        ["render-token"] = "RENDERUSDT",
    };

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

        if (!SymbolMap.TryGetValue(cfg.CoinId.ToLowerInvariant(), out var symbol))
            return new OracleResult { Success = false, Error = $"Unknown coin: {cfg.CoinId}" };

        var targetTs = new DateTimeOffset(market.ResolutionDate.ToUniversalTime()).ToUnixTimeMilliseconds();

        try
        {
            var url = "https://api.binance.com/api/v3/klines";
            var response = await _http.GetAsync($"{url}?symbol={symbol}&interval=1m&startTime={targetTs - 60_000}&endTime={targetTs + 60_000}&limit=2");
            if (!response.IsSuccessStatusCode)
                return new OracleResult { Success = false, Error = $"Binance returned {response.StatusCode}" };

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var candles = doc.RootElement.EnumerateArray().ToList();
            if (candles.Count == 0)
                return new OracleResult { Success = false, Error = "No candle data returned" };

            var target = candles.FirstOrDefault(c =>
                c[0].GetInt64() <= targetTs && targetTs < c[0].GetInt64() + 60_000);
            if (target.ValueKind == JsonValueKind.Undefined)
                target = candles[^1];

            var closePrice = decimal.Parse(target[4].GetString()!, CultureInfo.InvariantCulture);

            var yesWins = cfg.Condition switch
            {
                "below" => closePrice <= cfg.TargetPrice,
                _ => closePrice >= cfg.TargetPrice
            };

            var evidence = JsonSerializer.Serialize(new
            {
                source = "binance",
                symbol,
                closePrice,
                candleOpenTime = target[0].GetInt64(),
                targetTimestamp = targetTs,
                condition = cfg.Condition,
                targetPrice = cfg.TargetPrice,
            });

            return new OracleResult
            {
                Success = true,
                YesWins = yesWins,
                CurrentPrice = closePrice,
                Evidence = evidence
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Binance klines error for {CoinId}", cfg.CoinId);
            return new OracleResult { Success = false, Error = ex.Message };
        }
    }
}
