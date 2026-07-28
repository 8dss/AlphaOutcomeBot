using AlphaOutcomeBot.Core.Entities;

namespace AlphaOutcomeBot.Core.Interfaces.Repositories;

public interface IOutcomeRepository
{
    Task<Outcome?> GetByIdAsync(Guid id);
    Task<List<Outcome>> GetByMarketIdAsync(Guid marketId);
    Task AddAsync(Outcome outcome);
    Task UpdateAsync(Outcome outcome);
}