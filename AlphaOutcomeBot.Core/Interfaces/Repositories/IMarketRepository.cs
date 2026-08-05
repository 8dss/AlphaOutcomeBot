using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Interfaces.Repositories;

public interface IMarketRepository
{
    Task<Market?> GetByIdAsync(Guid id);
    Task<List<Market>> GetAllAsync(MarketStatus? status = null);
    Task<List<Market>> GetPendingResolutionAsync(DateTime now);
    Task<List<string>> GetCategoriesAsync();
    Task AddAsync(Market market);
    Task<Market> CreateAsync(Market market);
    Task UpdateAsync(Market market);
    Task DeleteAsync(Market market);
    Task<bool> HasActivityAsync(Guid marketId);
}