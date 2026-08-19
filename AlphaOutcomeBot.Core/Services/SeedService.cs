using System.Text.Json;
using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Services;

public class SeedService
{
    private readonly IUnitOfWork _uow;
    private readonly IOracleService _oracleService;

    private static readonly (string Title, string Desc, string Category, DateTime Date, decimal B, string? Oracle, string CoinId, string Condition, decimal ChangePct)[] SeedMarkets =
    {
        ("Будет ли Биткоин выше $120,000?", "Цена BTC на Binance в момент резолюции", "Crypto",
            DateTime.UtcNow.AddHours(24), 300m,
            @"{""type"":""crypto_price"",""coinId"":""bitcoin"",""targetPrice"":120000,""condition"":""above""}",
            "bitcoin", "above", 0),

        ("Будет ли Эфир выше $4,200?", "Цена ETH на Binance в момент резолюции", "Crypto",
            DateTime.UtcNow.AddHours(24), 200m,
            @"{""type"":""crypto_price"",""coinId"":""ethereum"",""targetPrice"":4200,""condition"":""above""}",
            "ethereum", "above", 0),

        ("Вырастет ли Solana более чем на 5% за 24 часа?", "Цена SOL на Binance в момент резолюции", "Crypto",
            DateTime.UtcNow.AddHours(24), 250m,
            @"{""type"":""crypto_price"",""coinId"":""solana"",""targetPrice"":0,""condition"":""above""}",
            "solana", "above", 5),

        ("Будет ли Биткоин ниже $115,000?", "Цена BTC на Binance в момент резолюции", "Crypto",
            DateTime.UtcNow.AddDays(7), 350m,
            @"{""type"":""crypto_price"",""coinId"":""bitcoin"",""targetPrice"":115000,""condition"":""below""}",
            "bitcoin", "below", 0),

        ("Упадёт ли XRP более чем на 3% за 24 часа?", "Цена XRP на Binance в момент резолюции", "Crypto",
            DateTime.UtcNow.AddHours(24), 180m,
            @"{""type"":""crypto_price"",""coinId"":""ripple"",""targetPrice"":0,""condition"":""below""}",
            "ripple", "below", 3),

        ("Победит ли «Реал Мадрид» против «Барселоны»?", "Матч футбол. Резолв вручную администратором", "Sports",
            DateTime.UtcNow.AddDays(4), 150m, null, "", "", 0),

        ("Победит ли «ПСЖ» против «Ливерпуля»?", "Матч футбол. Резолв вручную администратором", "Sports",
            DateTime.UtcNow.AddDays(6), 150m, null, "", "", 0),
    };

    public SeedService(IUnitOfWork uow, IOracleService oracleService)
    {
        _uow = uow;
        _oracleService = oracleService;
    }

    public async Task SeedAsync()
    {
        // 1. Убираем старые сид-рынки и фиктивные тестовые рынки
        await CleanOldSeedMarketsAsync();

        // 2. Добавляем недостающие сид-рынки (up-sert по заголовку)
        await EnsureSeedMarketsAsync();
    }

    private async Task CleanOldSeedMarketsAsync()
    {
        var oldTitles = new[]
        {
            "BTC > $100k by Dec 2026?", "ETH > $5k by Dec 2026?", "SOL > $250 by Q3 2026?",
            "Fed Rate Cut in 2026?", "S&P 500 > 6000 by Dec 2026?", "ADA > $3 by 2027?",
            "Global Crypto Market Cap > $5T?",
            "Test: BTC up this hour?", "Test: Will it rain?",
            "BTC изменение 5% за 1 час?", "TEST AUTO-RESOLVE", "Fed снизит ставку в 2026?",
            "S&P 500 выше 6000 к концу 2026?", "ETH выше $4,200 через 24 часа?",
            "SOL выше $260 к концу недели?", "BTC выше $118k через 72 часа?",
            "ADA ниже $2 через неделю?", "XRP выше $3 к концу месяца?",
            "BTC выше $115k к 1 сентября?", "BTC выше $120k через 24 часа?"
        };
        var all = await _uow.Markets.GetAllAsync();

        foreach (var market in all.Where(m => oldTitles.Contains(m.Title) || m.Title.StartsWith("TEST AUTO-RESOLVE")))
        {
            // рынки со ставками/позициями удалять нельзя — скрываем
            if (await _uow.Markets.HasActivityAsync(market.Id))
            {
                market.IsHidden = true;
                await _uow.Markets.UpdateAsync(market);
                Console.WriteLine($"Hidden old seed market (has activity): {market.Title}");
                continue;
            }

            await _uow.Markets.DeleteAsync(market);
            Console.WriteLine($"Removed old seed market: {market.Title}");
        }
    }

    private async Task EnsureSeedMarketsAsync()
    {
        var all = await _uow.Markets.GetAllAsync();
        var added = 0;

        foreach (var data in SeedMarkets)
        {
            if (all.Any(m => m.Title == data.Title && m.Status == MarketStatus.Open))
                continue;

            await CreateMarketAsync(data);
            added++;
        }

        if (added > 0)
            Console.WriteLine($"Seeded {added} new markets");
    }

    private async Task CreateMarketAsync((string Title, string Desc, string Category, DateTime Date, decimal B, string? Oracle, string CoinId, string Condition, decimal ChangePct) data)
    {
        var oracle = data.Oracle;

        // Процентные условия: пересчитываем targetPrice от текущей цены
        if (data.ChangePct != 0 && data.CoinId != "")
        {
            var current = await _oracleService.GetCurrentPriceAsync(data.CoinId);
            if (current != null && current > 0)
            {
                var target = data.Condition == "above"
                    ? current.Value * (1 + data.ChangePct / 100m)
                    : current.Value * (1 - data.ChangePct / 100m);
                oracle = System.Text.Json.JsonSerializer.Serialize(new
                {
                    type = "crypto_price",
                    coinId = data.CoinId,
                    targetPrice = target,
                    condition = data.Condition
                });
            }
        }

        var market = new Market
        {
            Title = data.Title,
            Description = data.Desc,
            Category = data.Category,
            ResolutionDate = data.Date,
            LiquidityB = data.B,
            Status = MarketStatus.Open,
            OracleConfig = oracle,
        };
        await _uow.Markets.AddAsync(market);

        var half = data.B / 2m;
        await _uow.Outcomes.AddAsync(new Outcome { MarketId = market.Id, Title = "Да", TotalStaked = half });
        await _uow.Outcomes.AddAsync(new Outcome { MarketId = market.Id, Title = "Нет", TotalStaked = half });

        await _uow.SaveChangesAsync();
    }
}
