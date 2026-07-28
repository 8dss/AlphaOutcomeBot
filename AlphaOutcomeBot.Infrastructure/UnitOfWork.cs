using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Infrastructure.Data;

namespace AlphaOutcomeBot.Infrastructure;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public IUserRepository Users { get; }
    public IMarketRepository Markets { get; }
    public IOutcomeRepository Outcomes { get; }
    public IBetRepository Bets { get; }
    public ITransactionRepository Transactions { get; }
    public IUserPositionRepository UserPositions { get; }

    public UnitOfWork(
        AppDbContext context,
        IUserRepository users,
        IMarketRepository markets,
        IOutcomeRepository outcomes,
        IBetRepository bets,
        ITransactionRepository transactions,
        IUserPositionRepository userPositions)
    {
        _context = context;
        Users = users;
        Markets = markets;
        Outcomes = outcomes;
        Bets = bets;
        Transactions = transactions;
        UserPositions = userPositions;
    }

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }
}
