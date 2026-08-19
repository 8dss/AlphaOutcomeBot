using System.Text.Json;
using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Services;

public class MarketService : IMarketService
{
    private readonly IMarketRepository _marketRepository;
    private readonly IOracleService _oracleService;

    private static readonly Dictionary<string, string> CoinNames = new()
    {
        ["bitcoin"] = "Биткоин",
        ["ethereum"] = "Эфир",
        ["solana"] = "Solana",
        ["ripple"] = "XRP",
        ["dogecoin"] = "Dogecoin",
        ["cardano"] = "Cardano",
        ["binancecoin"] = "BNB",
        ["tron"] = "TRON",
        ["litecoin"] = "Litecoin",
        ["polkadot"] = "Polkadot",
        ["avalanche-2"] = "Avalanche",
        ["chainlink"] = "Chainlink",
        ["the-open-network"] = "TON",
        ["aptos"] = "Aptos",
        ["sui"] = "Sui",
        ["near"] = "NEAR",
    };

    public MarketService(IMarketRepository marketRepository, IOracleService oracleService)
    {
        _marketRepository = marketRepository;
        _oracleService = oracleService;
    }

    public async Task<List<Market>> GetMarketsAsync(MarketStatus? status = null)
        => await _marketRepository.GetAllAsync(status);

    public async Task<Market?> GetMarketByIdAsync(Guid id)
        => await _marketRepository.GetByIdAsync(id);

    public async Task<List<string>> GetCategoriesAsync()
        => await _marketRepository.GetCategoriesAsync();

    public async Task<Market> CreateMarketAsync(string title, string description, DateTime resolutionDate, List<string> outcomeNames)
    {
        if (outcomeNames.Count < 2)
            throw new Exception("Рынок должен иметь минимум 2 исхода");

        var market = new Market
        {
            Title = title,
            Description = description,
            ResolutionDate = resolutionDate,
            Status = MarketStatus.Open,
            CreatedAt = DateTime.UtcNow,
            Outcomes = outcomeNames.Select(name => new Outcome
            {
                Title = name,
                TotalStaked = 0
            }).ToList()
        };

        return await _marketRepository.CreateAsync(market);
    }

    public async Task<Market> CreateMarketWithOracleAsync(string title, string description, DateTime resolutionDate, string category, long? creatorUserId, string oracleConfig)
    {
        var market = new Market
        {
            Title = title,
            Description = description,
            Category = category,
            ResolutionDate = resolutionDate,
            Status = MarketStatus.Pending,
            OracleConfig = oracleConfig,
            CreatorUserId = creatorUserId,
            CreatedAt = DateTime.UtcNow,
            Outcomes = new List<Outcome>
            {
                new Outcome { Title = "Да", TotalStaked = 0 },
                new Outcome { Title = "Нет", TotalStaked = 0 }
            }
        };

        return await _marketRepository.CreateAsync(market);
    }

    public async Task<Market> CreateCryptoMarketAsync(string assetId, string condition, decimal value, DateTime resolutionDate, long? creatorUserId)
    {
        assetId = assetId.ToLowerInvariant();
        if (!CoinNames.ContainsKey(assetId))
            throw new Exception("Неизвестный актив");

        var (targetPrice, conditionType, conditionText, title) = condition switch
        {
            "above" => (value, "above", $"выше ${value:N0}", $"Будет ли {CoinNames[assetId]} выше ${value:N0}?"),
            "below" => (value, "below", $"ниже ${value:N0}", $"Будет ли {CoinNames[assetId]} ниже ${value:N0}?"),
            "up" => (0m, "above", $"+{value:F1}%", $"Вырастет ли {CoinNames[assetId]} более чем на {value:F1}%?"),
            "down" => (0m, "below", $"-{value:F1}%", $"Упадёт ли {CoinNames[assetId]} более чем на {value:F1}%?"),
            _ => throw new Exception("Неизвестное условие")
        };

        if (condition is "up" or "down")
        {
            var current = await _oracleService.GetCurrentPriceAsync(assetId);
            if (current == null || current <= 0)
                throw new Exception("Не удалось получить текущую цену актива");
            targetPrice = condition == "up"
                ? current.Value * (1 + value / 100m)
                : current.Value * (1 - value / 100m);
        }

        var deadline = $"{resolutionDate:dd.MM.yyyy}";
        var description = $"{CoinNames[assetId]}: будет ли цена {conditionText} {deadline}?";

        var oracleConfig = JsonSerializer.Serialize(new
        {
            type = "crypto_price",
            coinId = assetId,
            targetPrice,
            condition = conditionType
        });

        var market = new Market
        {
            Title = title,
            Description = description,
            Category = "Crypto",
            ResolutionDate = resolutionDate,
            Status = MarketStatus.Pending,
            OracleConfig = oracleConfig,
            CreatorUserId = creatorUserId,
            CreatedAt = DateTime.UtcNow,
            Outcomes = new List<Outcome>
            {
                new Outcome { Title = "Да", TotalStaked = 0 },
                new Outcome { Title = "Нет", TotalStaked = 0 }
            }
        };

        return await _marketRepository.CreateAsync(market);
    }

    public async Task<Market> CreateSportMarketAsync(string homeTeam, string awayTeam, DateTime resolutionDate, long? creatorUserId)
    {
        homeTeam = homeTeam.Trim();
        awayTeam = awayTeam.Trim();
        if (homeTeam.Length < 2 || awayTeam.Length < 2)
            throw new Exception("Введите обе команды");

        var market = new Market
        {
            Title = $"Победит ли {homeTeam} против {awayTeam}?",
            Description = $"Матч: {homeTeam} vs {awayTeam} — {resolutionDate:dd.MM.yyyy}",
            Category = "Sports",
            ResolutionDate = resolutionDate,
            Status = MarketStatus.Pending,
            CreatorUserId = creatorUserId,
            CreatedAt = DateTime.UtcNow,
            Outcomes = new List<Outcome>
            {
                new Outcome { Title = "Да", TotalStaked = 0 },
                new Outcome { Title = "Нет", TotalStaked = 0 }
            }
        };

        return await _marketRepository.CreateAsync(market);
    }

    public async Task ApproveMarketAsync(Guid marketId)
    {
        var market = await _marketRepository.GetByIdAsync(marketId);
        if (market is null)
            throw new Exception("Рынок не найден");
        if (market.Status != MarketStatus.Pending)
            throw new Exception("Рынок не в статусе Pending");

        var half = market.LiquidityB / 2m;
        foreach (var outcome in market.Outcomes)
            outcome.TotalStaked = half;

        market.Status = MarketStatus.Open;
        await _marketRepository.UpdateAsync(market);
    }

    public async Task RejectMarketAsync(Guid marketId)
    {
        var market = await _marketRepository.GetByIdAsync(marketId);
        if (market is null)
            throw new Exception("Рынок не найден");
        if (market.Status != MarketStatus.Pending)
            throw new Exception("Рынок не в статусе Pending");

        await _marketRepository.DeleteAsync(market);
    }
}