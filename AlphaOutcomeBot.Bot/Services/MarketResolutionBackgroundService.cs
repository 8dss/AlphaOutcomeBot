using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Shared.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AlphaOutcomeBot.Bot.Services;

public class MarketResolutionBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MarketResolutionBackgroundService> _logger;

    public MarketResolutionBackgroundService(IServiceScopeFactory scopeFactory, ILogger<MarketResolutionBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("MarketResolutionBackgroundService started");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var resolutionService = scope.ServiceProvider.GetRequiredService<IResolutionService>();
                var markets = await resolutionService.GetExpiredMarketsAsync();
                foreach (var market in markets)
                {
                    try
                    {
                        var winningOutcome = market.Outcomes.OrderByDescending(o => o.TotalStaked).FirstOrDefault();
                        if (winningOutcome != null)
                        {
                            await resolutionService.ResolveMarketAsync(market.Id, winningOutcome.Id);
                            _logger.LogInformation("Auto-resolved market {MarketId} -> {OutcomeId}", market.Id, winningOutcome.Id);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to resolve market {MarketId}", market.Id);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in MarketResolutionBackgroundService");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}
