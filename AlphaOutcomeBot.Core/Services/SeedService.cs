using System.Text.Json;
using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Services;

public class SeedService
{
    private readonly IUnitOfWork _uow;

    public SeedService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task SeedAsync()
    {
        var existing = await _uow.Markets.GetAllAsync();
        if (existing.Any())
        {
            await EnsureTestMarketsAsync();
            return;
        }

        Console.WriteLine("Seeding markets...");

        var markets = new (string Title, string Desc, string Category, DateTime Date, decimal B, string? Oracle)[]
        {
            ("BTC > $100k by Dec 2026?", "Will Bitcoin surpass $100,000 by December 31, 2026?", "Crypto",
                new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc), 500m,
                @"{""type"":""crypto_price"",""coinId"":""bitcoin"",""targetPrice"":100000,""condition"":""above""}"),

            ("ETH > $5k by Dec 2026?", "Will Ethereum exceed $5,000 by end of 2026?", "Crypto",
                new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc), 300m,
                @"{""type"":""crypto_price"",""coinId"":""ethereum"",""targetPrice"":5000,""condition"":""above""}"),

            ("SOL > $250 by Q3 2026?", "Will Solana price exceed $250 by September 30, 2026?", "Crypto",
                new DateTime(2026, 9, 30, 23, 59, 0, DateTimeKind.Utc), 200m,
                @"{""type"":""crypto_price"",""coinId"":""solana"",""targetPrice"":250,""condition"":""above""}"),

            ("Fed Rate Cut in 2026?", "Will the Fed cut interest rates at least once in 2026?", "Finance",
                new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc), 400m, null),

            ("S&P 500 > 6000 by Dec 2026?", "Will the S&P 500 close above 6000 by end of 2026?", "Finance",
                new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc), 350m, null),

            ("ADA > $3 by 2027?", "Will Cardano exceed $3 by January 2027?", "Crypto",
                new DateTime(2027, 1, 31, 23, 59, 0, DateTimeKind.Utc), 150m,
                @"{""type"":""crypto_price"",""coinId"":""cardano"",""targetPrice"":3,""condition"":""above""}"),

            ("Global Crypto Market Cap > $5T?", "Will total crypto market cap exceed $5 trillion in 2026?", "Crypto",
                new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc), 600m, null),
        };

        foreach (var (title, desc, category, date, b, oracle) in markets)
        {
            var market = new Market
            {
                Title = title,
                Description = desc,
                Category = category,
                ResolutionDate = date,
                LiquidityB = b,
                Status = MarketStatus.Open,
                OracleConfig = oracle,
            };
            await _uow.Markets.AddAsync(market);

            var half = b / 2m;
            await _uow.Outcomes.AddAsync(new Outcome { MarketId = market.Id, Title = "Да", TotalStaked = half });
            await _uow.Outcomes.AddAsync(new Outcome { MarketId = market.Id, Title = "Нет", TotalStaked = half });
        }

        await _uow.SaveChangesAsync();
        Console.WriteLine("Seeded 7 markets with 50/50 pools");
        await EnsureTestMarketsAsync();
    }

    private async Task EnsureTestMarketsAsync()
    {
        var all = await _uow.Markets.GetAllAsync();
        var now = DateTime.UtcNow;

        var testMarkets = new (string Title, string Desc, string Category, DateTime Date, decimal B, string? Oracle)[]
        {
            ("Test: BTC up this hour?", "Bitcoin price check (expires in 2 min)", "Crypto", now.AddMinutes(2), 100m,
                @"{""type"":""crypto_price"",""coinId"":""bitcoin"",""targetPrice"":0,""condition"":""above""}"),
            ("Test: Will it rain?", "Local weather (expires in 3 min)", "Finance", now.AddMinutes(3), 80m, null),
        };

        foreach (var (title, desc, category, date, b, oracle) in testMarkets)
        {
            if (all.Any(m => m.Title == title && m.Status == MarketStatus.Pending))
                continue;

            var market = new Market
            {
                Title = title,
                Description = desc,
                Category = category,
                ResolutionDate = date,
                LiquidityB = b,
                Status = MarketStatus.Open,
                OracleConfig = oracle,
            };
            await _uow.Markets.AddAsync(market);

            var half = b / 2m;
            await _uow.Outcomes.AddAsync(new Outcome { MarketId = market.Id, Title = "Да", TotalStaked = half });
            await _uow.Outcomes.AddAsync(new Outcome { MarketId = market.Id, Title = "Нет", TotalStaked = half });
        }

        await _uow.SaveChangesAsync();
    }
}
