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
                var marketService = scope.ServiceProvider.GetRequiredService<IMarketService>();

                // 1. Try to resolve expired markets with oracles
                var expired = await resolutionService.GetExpiredMarketsAsync();
                foreach (var market in expired)
                {
                    var (resolved, msg) = await resolutionService.TryAutoResolveAsync(market);
                    if (resolved)
                        _logger.LogInformation(msg);
                    else
                        _logger.LogWarning("Failed to auto-resolve {MarketId}: {Msg}", market.Id, msg);
                }

                // 2. For markets with oracle config that haven't expired yet, check early
                var allOpen = await marketService.GetMarketsAsync(MarketStatus.Open);
                foreach (var market in allOpen)
                {
                    if (string.IsNullOrEmpty(market.OracleConfig)) continue;
                    var (resolved, msg) = await resolutionService.TryAutoResolveAsync(market);
                    if (resolved)
                        _logger.LogInformation("Early resolve: {Msg}", msg);
                    else if (msg != "Not yet expired")
                        _logger.LogWarning("Oracle check {MarketId}: {Msg}", market.Id, msg);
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
