using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaOutcomeBot.Infrastructure.Repositories;

public class BetRepository : IBetRepository
{
    private readonly AppDbContext _context;

    public BetRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Bet?> GetByIdAsync(Guid id)
        => await _context.Bets
            .Include(b => b.Outcome)
            .Include(b => b.Market)
            .FirstOrDefaultAsync(b => b.Id == id);

    public async Task<List<Bet>> GetByUserIdAsync(long userId)
        => await _context.Bets
            .Include(b => b.Market)
            .Include(b => b.Outcome)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

    public async Task<List<Bet>> GetByMarketIdAsync(Guid marketId)
        => await _context.Bets
            .Include(b => b.User)
            .Where(b => b.MarketId == marketId)
            .ToListAsync();

    public async Task<Bet> CreateAsync(Bet bet)
    {
        _context.Bets.Add(bet);
        await _context.SaveChangesAsync();
        return bet;
    }

    public async Task UpdateAsync(Bet bet)
    {
        _context.Bets.Update(bet);
        await _context.SaveChangesAsync();
    }
}