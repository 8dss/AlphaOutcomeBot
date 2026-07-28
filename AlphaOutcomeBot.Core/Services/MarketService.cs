using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Services;

public class MarketService : IMarketService
{
    private readonly IMarketRepository _marketRepository;

    public MarketService(IMarketRepository marketRepository)
    {
        _marketRepository = marketRepository;
    }

    public async Task<List<Market>> GetMarketsAsync(MarketStatus? status = null)
        => await _marketRepository.GetAllAsync(status);

    public async Task<Market?> GetMarketByIdAsync(Guid id)
        => await _marketRepository.GetByIdAsync(id);

    public async Task<List<string>> GetCategoriesAsync()
        => await _marketRepository.GetCategoriesAsync();

    public async Task<Market> CreateMarketAsync(string title, string description, DateTime resolutionDate, List<string> outcomeNames)
    {
        if (outcomeNames.Count < 2)
            throw new Exception("Рынок должен иметь минимум 2 исхода");

        var market = new Market
        {
            Title = title,
            Description = description,
            ResolutionDate = resolutionDate,
            Status = MarketStatus.Open,
            CreatedAt = DateTime.UtcNow,
            Outcomes = outcomeNames.Select(name => new Outcome
            {
                Title = name,
                TotalStaked = 0
            }).ToList()
        };

        return await _marketRepository.CreateAsync(market);
    }
}