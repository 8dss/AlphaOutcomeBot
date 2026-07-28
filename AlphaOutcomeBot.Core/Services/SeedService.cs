using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;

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

        var markets = new[]
        {
            ("BTC > $100k by Dec 2026?", "Will Bitcoin surpass $100,000 by December 31, 2026?", "Crypto", new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc), 500m),
            ("ETH 2.0 Staking Rewards > 5%?", "Will Ethereum staking rewards exceed 5% APY by end of 2026?", "Crypto", new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc), 300m),
            ("SOL > $250 by Q3 2026?", "Will Solana price exceed $250 by September 30, 2026?", "Crypto", new DateTime(2026, 9, 30, 23, 59, 0, DateTimeKind.Utc), 200m),
            ("Fed Rate Cut in 2026?", "Will the Fed cut interest rates at least once in 2026?", "Finance", new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc), 400m),
            ("S&P 500 > 6000 by Dec 2026?", "Will the S&P 500 close above 6000 by end of 2026?", "Finance", new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc), 350m),
            ("ADA > $3 by 2027?", "Will Cardano exceed $3 by January 2027?", "Crypto", new DateTime(2027, 1, 31, 23, 59, 0, DateTimeKind.Utc), 150m),
            ("Global Crypto Market Cap > $5T?", "Will total crypto market cap exceed $5 trillion in 2026?", "Crypto", new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc), 600m),
        };

        foreach (var (title, desc, category, date, b) in markets)
        {
            var market = new Market
            {
                Title = title,
                Description = desc,
                Category = category,
                ResolutionDate = date,
                LiquidityB = b,
                Status = 0,
            };
            await _uow.Markets.AddAsync(market);

            var yesOutcome = new Outcome
            {
                MarketId = market.Id,
                Title = "Да",
                TotalStaked = b * 0.6m,
            };
            var noOutcome = new Outcome
            {
                MarketId = market.Id,
                Title = "Нет",
                TotalStaked = b * 0.4m,
            };
            await _uow.Outcomes.AddAsync(yesOutcome);
            await _uow.Outcomes.AddAsync(noOutcome);
        }

        await _uow.SaveChangesAsync();
        Console.WriteLine("Seeded 7 markets");
        await EnsureTestMarketsAsync();
    }

    private async Task EnsureTestMarketsAsync()
    {
        var all = await _uow.Markets.GetAllAsync();
        var now = DateTime.UtcNow;

        var testMarkets = new[]
        {
            ("Test: BTC up this hour?", "Bitcoin price movement prediction (expires in 2 min)", "Crypto", now.AddMinutes(2), 100m),
            ("Test: Will it rain?", "Local weather prediction (expires in 3 min)", "Finance", now.AddMinutes(3), 80m),
        };

        foreach (var (title, desc, category, date, b) in testMarkets)
        {
            if (all.Any(m => m.Title == title && m.Status == 0))
                continue;

            var market = new Market
            {
                Title = title,
                Description = desc,
                Category = category,
                ResolutionDate = date,
                LiquidityB = b,
                Status = 0,
            };
            await _uow.Markets.AddAsync(market);

            var yesOutcome = new Outcome
            {
                MarketId = market.Id,
                Title = "Да",
                TotalStaked = b * 0.55m,
            };
            var noOutcome = new Outcome
            {
                MarketId = market.Id,
                Title = "Нет",
                TotalStaked = b * 0.45m,
            };
            await _uow.Outcomes.AddAsync(yesOutcome);
            await _uow.Outcomes.AddAsync(noOutcome);
        }

        await _uow.SaveChangesAsync();
    }
}
