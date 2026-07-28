using AlphaOutcomeBot.Core.Entities;

namespace AlphaOutcomeBot.Core.Interfaces.Services;

public interface IUserService
{
    Task<User> GetOrCreateUserAsync(long telegramId, string? username, string? firstName);
    Task<decimal> GetBalanceAsync(long userId);
    Task DepositAsync(long userId, decimal amount);
    Task WithdrawAsync(long userId, decimal amount);
}