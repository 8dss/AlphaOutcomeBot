using AlphaOutcomeBot.Core.Interfaces.Services;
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

                // Ретро-резолвинг: подхватывает все просроченные рынки,
                // включая упавшие (ResolutionFailed) и брошенные после рестарта (ResolutionPending)
                var pending = await resolutionService.GetPendingResolutionAsync();
                foreach (var market in pending)
                {
                    var (resolved, msg) = await resolutionService.TryAutoResolveAsync(market);
                    if (resolved)
                        _logger.LogInformation("Auto-resolved market {MarketId}: {Msg}", market.Id, msg);
                    else
                        _logger.LogWarning("Auto-resolve {MarketId}: {Msg}", market.Id, msg);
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
