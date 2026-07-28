using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Interfaces.Services;

public interface IMarketService
{
    Task<List<Market>> GetMarketsAsync(MarketStatus? status = null);
    Task<Market?> GetMarketByIdAsync(Guid id);
    Task<Market> CreateMarketAsync(string title, string description, DateTime resolutionDate, List<string> outcomeNames);
    Task<Market> CreateMarketWithOracleAsync(string title, string description, DateTime resolutionDate, string category, long? creatorUserId, string oracleConfig);
    Task ApproveMarketAsync(Guid marketId);
    Task RejectMarketAsync(Guid marketId);
    Task<List<string>> GetCategoriesAsync();
}