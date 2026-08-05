using AlphaOutcomeBot.Core.Entities;

namespace AlphaOutcomeBot.Core.Interfaces.Services;

public interface IResolutionService
{
    Task ResolveMarketAsync(Guid marketId, Guid winningOutcomeId);
    Task<List<Market>> GetPendingResolutionAsync();
    Task<(bool Resolved, string Message)> TryAutoResolveAsync(Market market);
}
