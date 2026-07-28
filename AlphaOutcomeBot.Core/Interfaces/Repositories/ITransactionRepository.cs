using AlphaOutcomeBot.Core.Entities;

namespace AlphaOutcomeBot.Core.Interfaces.Repositories;

public interface ITransactionRepository
{
    Task<List<Transaction>> GetByUserIdAsync(long userId);
    Task<Transaction> CreateAsync(Transaction transaction);
    Task AddAsync(Transaction transaction);
}