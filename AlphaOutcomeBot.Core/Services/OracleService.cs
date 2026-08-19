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
    Task<decimal?> GetCurrentPriceAsync(string coinId);
    Task<List<PricePoint>> GetChartAsync(string coinId, string period);
}

public class PricePoint
{
    public long Time { get; set; }
    public decimal Price { get; set; }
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

    public static IReadOnlyDictionary<string, string> Assets => new Dictionary<string, string>
    {
        ["bitcoin"] = "BTC",
        ["ethereum"] = "ETH",
        ["solana"] = "SOL",
        ["ripple"] = "XRP",
        ["dogecoin"] = "DOGE",
        ["cardano"] = "ADA",
        ["binancecoin"] = "BNB",
        ["tron"] = "TRX",
        ["litecoin"] = "LTC",
        ["polkadot"] = "DOT",
        ["avalanche-2"] = "AVAX",
        ["chainlink"] = "LINK",
        ["the-open-network"] = "TON",
        ["aptos"] = "APT",
        ["sui"] = "SUI",
        ["near"] = "NEAR",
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
        try { cfg = JsonSerializer.Deserialize<OracleConfig>(market.OracleConfig, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); }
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

    public async Task<decimal?> GetCurrentPriceAsync(string coinId)
    {
        if (!SymbolMap.TryGetValue(coinId.ToLowerInvariant(), out var symbol))
            return null;

        try
        {
            var response = await _http.GetAsync($"https://api.binance.com/api/v3/ticker/price?symbol={symbol}");
            if (!response.IsSuccessStatusCode) return null;
            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            return decimal.Parse(doc.RootElement.GetProperty("price").GetString()!, CultureInfo.InvariantCulture);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Binance ticker error for {CoinId}", coinId);
            return null;
        }
    }

    public async Task<List<PricePoint>> GetChartAsync(string coinId, string period)
    {
        if (!SymbolMap.TryGetValue(coinId.ToLowerInvariant(), out var symbol))
            return new List<PricePoint>();

        var (interval, limit) = period switch
        {
            "1h" => ("1m", 60),
            "4h" => ("5m", 48),
            "24h" => ("15m", 96),
            "7d" => ("1h", 168),
            _ => ("4h", 180) // 30d
        };

        try
        {
            var url = $"https://api.binance.com/api/v3/klines?symbol={symbol}&interval={interval}&limit={limit}";
            var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode) return new List<PricePoint>();

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.EnumerateArray()
                .Select(c => new PricePoint
                {
                    Time = c[0].GetInt64(),
                    Price = decimal.Parse(c[4].GetString()!, CultureInfo.InvariantCulture)
                })
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Binance chart error for {CoinId}", coinId);
            return new List<PricePoint>();
        }
    }
}
