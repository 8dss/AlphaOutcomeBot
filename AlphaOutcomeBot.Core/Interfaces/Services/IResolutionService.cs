namespace AlphaOutcomeBot.Core.Interfaces.Services;

public interface IResolutionService
{
    Task ResolveMarketAsync(Guid marketId, Guid winningOutcomeId);
}