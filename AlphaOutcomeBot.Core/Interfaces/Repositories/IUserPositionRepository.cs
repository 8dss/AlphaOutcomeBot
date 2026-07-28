using AlphaOutcomeBot.Core.Entities;

namespace AlphaOutcomeBot.Core.Interfaces.Repositories;

public interface IUserPositionRepository
{
    Task<UserPosition?> GetAsync(Guid id);
    Task<UserPosition?> GetByUserAndOutcomeAsync(long userId, Guid outcomeId);
    Task<List<UserPosition>> GetByUserAsync(long userId);
    Task<List<UserPosition>> GetByMarketAsync(Guid marketId);
    Task AddAsync(UserPosition position);
    Task UpdateAsync(UserPosition position);
}
