namespace AlphaOutcomeBot.Core.Interfaces.Repositories;

public interface IUnitOfWork
{
    IUserRepository Users { get; }
    IMarketRepository Markets { get; }
    IOutcomeRepository Outcomes { get; }
    IBetRepository Bets { get; }
    ITransactionRepository Transactions { get; }
    IUserPositionRepository UserPositions { get; }
    Task<int> SaveChangesAsync();
}
