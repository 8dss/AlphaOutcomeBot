using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Shared.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AlphaOutcomeBot.Bot.Services;

public class TradingSimulationService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TradingSimulationService> _logger;
    private static readonly Random _rng = new();

    public TradingSimulationService(IServiceScopeFactory scopeFactory, ILogger<TradingSimulationService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        _logger.LogInformation("TradingSimulationService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var resolutionService = scope.ServiceProvider.GetRequiredService<IResolutionService>();
                var markets = await resolutionService.GetPendingResolutionAsync();
                var expiredIds = markets.Select(m => m.Id).ToHashSet();

                var marketService = scope.ServiceProvider.GetRequiredService<IMarketService>();
                var ammService = scope.ServiceProvider.GetRequiredService<IAMMService>();
                var userService = scope.ServiceProvider.GetRequiredService<IUserService>();

                var activeMarkets = await marketService.GetMarketsAsync(MarketStatus.Open);
                var nearExpiry = activeMarkets
                    .Where(m => !expiredIds.Contains(m.Id))
                    .Where(m => (m.ResolutionDate - DateTime.UtcNow).TotalMinutes < 5)
                    .ToList();

                foreach (var market in nearExpiry)
                {
                    var traderId = _rng.Next(999999, 9999999);
                    try
                    {
                        await userService.GetOrCreateUserAsync(traderId, $"trader_{traderId}", $"Trader_{traderId}");
                        var prices = await ammService.GetMarketPricesAsync(market.Id);
                        var balance = await userService.GetBalanceAsync(traderId);

                        var isYes = _rng.Next(2) == 0;
                        var outcomeId = isYes ? market.Outcomes.First().Id : market.Outcomes.Skip(1).First().Id;
                        var amount = Math.Round((decimal)(_rng.NextDouble() * 4 + 1), 2);

                        if (balance >= amount && market.Status == MarketStatus.Open)
                        {
                            await ammService.BuySharesAsync(traderId, market.Id, outcomeId, amount);
                            _logger.LogDebug("Simulated trade: user={UserId} market={MarketId} amount={Amount}", traderId, market.Id, amount);
                        }
                    }
                    catch (Exception) { }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in TradingSimulationService");
            }

            await Task.Delay(TimeSpan.FromSeconds(8), stoppingToken);
        }
    }
}
