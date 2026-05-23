using AlphaOutcomeBot.Core.Entities;

namespace AlphaOutcomeBot.Core.Interfaces.Repositories;

public interface IBetRepository
{
    Task<Bet?> GetByIdAsync(Guid id);
    Task<List<Bet>> GetByUserIdAsync(long userId);
    Task<List<Bet>> GetByMarketIdAsync(Guid marketId);
    Task<Bet> CreateAsync(Bet bet);
    Task UpdateAsync(Bet bet);
}