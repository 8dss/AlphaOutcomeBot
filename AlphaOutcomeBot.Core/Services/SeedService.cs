using System.Text.Json;
using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Services;

public class SeedService
{
    private readonly IUnitOfWork _uow;

    private static readonly (string Title, string Desc, string Category, DateTime Date, decimal B, string? Oracle)[] SeedMarkets =
    {
        ("BTC выше $120k через 24 часа?", "Будет ли Bitcoin выше $120,000 через 24 часа от старта?", "Crypto",
            DateTime.UtcNow.AddHours(24), 300m,
            @"{""type"":""crypto_price"",""coinId"":""bitcoin"",""targetPrice"":120000,""condition"":""above""}"),

        ("ETH выше $4,200 через 24 часа?", "Будет ли Ethereum выше $4,200 через 24 часа от старта?", "Crypto",
            DateTime.UtcNow.AddHours(24), 200m,
            @"{""type"":""crypto_price"",""coinId"":""ethereum"",""targetPrice"":4200,""condition"":""above""}"),

        ("SOL выше $260 к концу недели?", "Будет ли Solana выше $260 к концу недели?", "Crypto",
            DateTime.UtcNow.AddDays(6), 250m,
            @"{""type"":""crypto_price"",""coinId"":""solana"",""targetPrice"":260,""condition"":""above""}"),

        ("BTC выше $118k через 72 часа?", "Будет ли Bitcoin выше $118,000 через 72 часа от старта?", "Crypto",
            DateTime.UtcNow.AddHours(72), 350m,
            @"{""type"":""crypto_price"",""coinId"":""bitcoin"",""targetPrice"":118000,""condition"":""above""}"),

        ("ADA ниже $2 через неделю?", "Будет ли Cardano ниже $2 через неделю?", "Crypto",
            DateTime.UtcNow.AddDays(7), 150m,
            @"{""type"":""crypto_price"",""coinId"":""cardano"",""targetPrice"":2,""condition"":""below""}"),

        ("XRP выше $3 к концу месяца?", "Будет ли XRP выше $3 к концу месяца?", "Crypto",
            DateTime.UtcNow.AddDays(25), 180m,
            @"{""type"":""crypto_price"",""coinId"":""ripple"",""targetPrice"":3,""condition"":""above""}"),

        ("BTC выше $115k к 1 сентября?", "Будет ли Bitcoin выше $115,000 к 1 сентября 2026?", "Crypto",
            new DateTime(2026, 9, 1, 23, 59, 0, DateTimeKind.Utc), 500m,
            @"{""type"":""crypto_price"",""coinId"":""bitcoin"",""targetPrice"":115000,""condition"":""above""}"),

        ("Fed снизит ставку в 2026?", "Снизит ли ФРС процентную ставку хотя бы раз в 2026 году?", "Finance",
            new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc), 400m, null),

        ("S&P 500 выше 6000 к концу 2026?", "Закроется ли S&P 500 выше 6000 к концу 2026?", "Finance",
            new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc), 350m, null),
    };

    public SeedService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task SeedAsync()
    {
        // 1. Удаляем старые сид-рынки с далёкими дедлайнами (на которых нет ставок)
        await CleanOldSeedMarketsAsync();

        // 2. Добавляем недостающие сид-рынки (up-sert по заголовку)
        await EnsureSeedMarketsAsync();

        // 3. Короткие тестовые рынки
        await EnsureTestMarketsAsync();
    }

    private async Task CleanOldSeedMarketsAsync()
    {
        var oldTitles = new[]
        {
            "BTC > $100k by Dec 2026?", "ETH > $5k by Dec 2026?", "SOL > $250 by Q3 2026?",
            "Fed Rate Cut in 2026?", "S&P 500 > 6000 by Dec 2026?", "ADA > $3 by 2027?",
            "Global Crypto Market Cap > $5T?",
            "Test: BTC up this hour?", "Test: Will it rain?"
        };
        var all = await _uow.Markets.GetAllAsync();
        foreach (var market in all.Where(m => oldTitles.Contains(m.Title)))
        {
            // рынки со ставками/позициями удалять нельзя — пропускаем
            if (await _uow.Markets.HasActivityAsync(market.Id))
            {
                Console.WriteLine($"Keep old seed market (has activity): {market.Title}");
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

    private async Task CreateMarketAsync((string Title, string Desc, string Category, DateTime Date, decimal B, string? Oracle) data)
    {
        var market = new Market
        {
            Title = data.Title,
            Description = data.Desc,
            Category = data.Category,
            ResolutionDate = data.Date,
            LiquidityB = data.B,
            Status = MarketStatus.Open,
            OracleConfig = data.Oracle,
        };
        await _uow.Markets.AddAsync(market);

        var half = data.B / 2m;
        await _uow.Outcomes.AddAsync(new Outcome { MarketId = market.Id, Title = "Да", TotalStaked = half });
        await _uow.Outcomes.AddAsync(new Outcome { MarketId = market.Id, Title = "Нет", TotalStaked = half });

        await _uow.SaveChangesAsync();
    }

    private async Task EnsureTestMarketsAsync()
    {
        var all = await _uow.Markets.GetAllAsync();
        var now = DateTime.UtcNow;

        var testMarkets = new (string Title, string Desc, string Category, DateTime Date, decimal B, string? Oracle)[]
        {
            ("BTC изменение 5% за 1 час?", "Проверка резолвинга: цена BTC через 1 час", "Crypto", now.AddMinutes(60), 100m,
                @"{""type"":""crypto_price"",""coinId"":""bitcoin"",""targetPrice"":0,""condition"":""above""}"),
        };

        foreach (var (title, desc, category, date, b, oracle) in testMarkets)
        {
            if (all.Any(m => m.Title == title && m.Status == MarketStatus.Open))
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

            await _uow.SaveChangesAsync();
            Console.WriteLine($"Added test market: {title}");
        }
    }
}