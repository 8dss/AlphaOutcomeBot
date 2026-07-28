using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaOutcomeBot.Infrastructure.Repositories;

public class UserPositionRepository : IUserPositionRepository
{
    private readonly AppDbContext _context;

    public UserPositionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<UserPosition?> GetAsync(Guid id)
        => await _context.Set<UserPosition>()
            .Include(p => p.Market)
            .Include(p => p.Outcome)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<UserPosition?> GetByUserAndOutcomeAsync(long userId, Guid outcomeId)
        => await _context.Set<UserPosition>()
            .FirstOrDefaultAsync(p => p.UserId == userId && p.OutcomeId == outcomeId);

    public async Task<List<UserPosition>> GetByUserAsync(long userId)
        => await _context.Set<UserPosition>()
            .Include(p => p.Market)
            .Include(p => p.Outcome)
            .Where(p => p.UserId == userId && p.Shares > 0)
            .ToListAsync();

    public async Task<List<UserPosition>> GetByMarketAsync(Guid marketId)
        => await _context.Set<UserPosition>()
            .Where(p => p.MarketId == marketId && p.Shares > 0)
            .ToListAsync();

    public async Task AddAsync(UserPosition position)
    {
        await _context.Set<UserPosition>().AddAsync(position);
    }

    public async Task UpdateAsync(UserPosition position)
    {
        _context.Set<UserPosition>().Update(position);
    }
}
