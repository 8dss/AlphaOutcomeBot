using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Infrastructure.Data;
using AlphaOutcomeBot.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace AlphaOutcomeBot.Infrastructure.Repositories;

public class MarketRepository : IMarketRepository
{
    private readonly AppDbContext _context;

    public MarketRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Market?> GetByIdAsync(Guid id)
        => await _context.Markets
            .Include(m => m.Outcomes)
            .FirstOrDefaultAsync(m => m.Id == id);

    public async Task<List<Market>> GetAllAsync(MarketStatus? status = null)
    {
        var query = _context.Markets.Include(m => m.Outcomes).AsQueryable();

        if (status.HasValue)
            query = query.Where(m => m.Status == status.Value);

        return await query
            .Where(m => !m.IsHidden)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<string>> GetCategoriesAsync()
        => await _context.Markets
            .Where(m => m.Category != null && m.Category != "" && !m.IsHidden)
            .Select(m => m.Category)
            .Distinct()
            .ToListAsync();

    public async Task<List<Market>> GetPendingResolutionAsync(DateTime now)
        => await _context.Markets
            .Include(m => m.Outcomes)
            .Where(m => (m.Status == MarketStatus.Open
                         || m.Status == MarketStatus.ResolutionPending
                         || m.Status == MarketStatus.ResolutionFailed)
                        && m.ResolutionDate <= now)
            .OrderBy(m => m.ResolutionDate)
            .ToListAsync();

    public async Task<bool> HasActivityAsync(Guid marketId)
        => await _context.Bets.AnyAsync(b => b.MarketId == marketId)
           || await _context.UserPositions.AnyAsync(p => p.MarketId == marketId);

    public async Task AddAsync(Market market)
    {
        _context.Markets.Add(market);
    }

    public async Task<Market> CreateAsync(Market market)
    {
        _context.Markets.Add(market);
        await _context.SaveChangesAsync();
        return market;
    }

    public async Task UpdateAsync(Market market)
    {
        _context.Markets.Update(market);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Market market)
    {
        _context.Markets.Remove(market);
        await _context.SaveChangesAsync();
    }
}