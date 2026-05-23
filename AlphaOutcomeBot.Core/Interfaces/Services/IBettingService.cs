using AlphaOutcomeBot.Core.Entities;

namespace AlphaOutcomeBot.Core.Interfaces.Services;

public interface IBettingService
{
    Task<Bet> PlaceBetAsync(long userId, Guid outcomeId, decimal amount);
    Task<decimal> GetOddsAsync(Guid outcomeId);
    Task<decimal> CalculatePotentialPayoutAsync(Guid outcomeId, decimal amount);
    Task<List<Bet>> GetBetsByUserIdAsync(long userId);
}