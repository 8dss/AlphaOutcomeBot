using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaOutcomeBot.Infrastructure.Repositories;

public class OutcomeRepository : IOutcomeRepository
{
    private readonly AppDbContext _context;

    public OutcomeRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Outcome?> GetByIdAsync(Guid id)
        => await _context.Outcomes
            .Include(o => o.Market)
            .ThenInclude(m => m.Outcomes)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<List<Outcome>> GetByMarketIdAsync(Guid marketId)
        => await _context.Outcomes
            .Where(o => o.MarketId == marketId)
            .ToListAsync();

    public async Task AddAsync(Outcome outcome)
    {
        _context.Outcomes.Add(outcome);
    }

    public async Task UpdateAsync(Outcome outcome)
    {
        _context.Outcomes.Update(outcome);
        await _context.SaveChangesAsync();
    }
}