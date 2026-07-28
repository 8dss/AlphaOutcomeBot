using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Interfaces.Services;

public interface IMarketService
{
    Task<List<Market>> GetMarketsAsync(MarketStatus? status = null);
    Task<Market?> GetMarketByIdAsync(Guid id);
    Task<Market> CreateMarketAsync(string title, string description, DateTime resolutionDate, List<string> outcomeNames);
    Task<List<string>> GetCategoriesAsync();
}