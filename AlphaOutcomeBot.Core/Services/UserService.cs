using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly ITransactionRepository _transactionRepository;

    public UserService(IUserRepository userRepository, ITransactionRepository transactionRepository)
    {
        _userRepository = userRepository;
        _transactionRepository = transactionRepository;
    }

    public async Task<User> GetOrCreateUserAsync(long telegramId, string? username, string? firstName)
    {
        var user = await _userRepository.GetByIdAsync(telegramId);

        if (user is not null)
            return user;

        user = new User
        {
            Id = telegramId,
            Username = username ?? $"user_{telegramId}",
            FirstName = firstName ?? $"User_{telegramId}",
            Balance = 1000m,
            CreatedAt = DateTime.UtcNow
        };

        return await _userRepository.CreateAsync(user);
    }

    public async Task<decimal> GetBalanceAsync(long userId)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null)
        {
            await GetOrCreateUserAsync(userId, null, null);
            user = await _userRepository.GetByIdAsync(userId);
        }
        return user!.Balance;
    }

    public async Task DepositAsync(long userId, decimal amount)
    {
        if (amount <= 0) throw new Exception("Сумма должна быть больше нуля");

        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null) throw new Exception("Пользователь не найден");

        user.Balance += amount;
        await _userRepository.UpdateAsync(user);

        await _transactionRepository.CreateAsync(new Transaction
        {
            UserId = userId,
            Type = TransactionType.Deposit,
            Amount = amount,
            Description = $"Пополнение баланса на {amount}",
            CreatedAt = DateTime.UtcNow
        });
    }

    public async Task WithdrawAsync(long userId, decimal amount)
    {
        if (amount <= 0) throw new Exception("Сумма должна быть больше нуля");

        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null) throw new Exception("Пользователь не найден");
        if (user.Balance < amount) throw new Exception("Недостаточно средств");

        user.Balance -= amount;
        await _userRepository.UpdateAsync(user);
    }
}