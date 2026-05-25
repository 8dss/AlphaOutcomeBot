using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Services;

public class BettingService : IBettingService
{
    private readonly IUserRepository _userRepository;
    private readonly IMarketRepository _marketRepository;
    private readonly IOutcomeRepository _outcomeRepository;
    private readonly IBetRepository _betRepository;
    private readonly ITransactionRepository _transactionRepository;

    private const decimal CommissionRate = 0.05m; // 5% комиссия
    public async Task<List<Bet>> GetBetsByUserIdAsync(long userId)
    => await _betRepository.GetByUserIdAsync(userId);
    public BettingService(
        IUserRepository userRepository,
        IMarketRepository marketRepository,
        IOutcomeRepository outcomeRepository,
        IBetRepository betRepository,
        ITransactionRepository transactionRepository)
    {
        _userRepository = userRepository;
        _marketRepository = marketRepository;
        _outcomeRepository = outcomeRepository;
        _betRepository = betRepository;
        _transactionRepository = transactionRepository;
    }

    public async Task<decimal> GetOddsAsync(Guid outcomeId)
    {
        var outcome = await _outcomeRepository.GetByIdAsync(outcomeId);
        if (outcome is null) throw new Exception("Исход не найден");

        var totalPool = outcome.Market.Outcomes.Sum(o => o.TotalStaked);
        if (totalPool == 0) return 0.5m;

        return outcome.TotalStaked / totalPool;
    }

    public async Task<decimal> CalculatePotentialPayoutAsync(Guid outcomeId, decimal amount)
    {
        var outcome = await _outcomeRepository.GetByIdAsync(outcomeId);
        if (outcome is null) throw new Exception("Исход не найден");

        var totalPool = outcome.Market.Outcomes.Sum(o => o.TotalStaked) + amount;
        var outcomePool = outcome.TotalStaked + amount;

        if (outcomePool == 0) return 0;

        var payout = (amount / outcomePool) * totalPool;
        return payout * (1 - CommissionRate);
    }

    public async Task<Bet> PlaceBetAsync(long userId, Guid outcomeId, decimal amount)
    {
        if (amount <= 0)
            throw new Exception("Сумма ставки должна быть больше нуля");

        if (amount < 0.50m)
            throw new Exception("Минимальная сумма ставки $0.50");

        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null) throw new Exception("Пользователь не найден");

        if (user.Balance < amount)
            throw new Exception("Недостаточно средств на балансе");
        // проверка что юзер ещё не ставил в этом рынке
        var outcome = await _outcomeRepository.GetByIdAsync(outcomeId);
        if (outcome is null) throw new Exception("Исход не найден");
        if (outcome.Market.Status != MarketStatus.Open)
            throw new Exception("Рынок закрыт для ставок");

        var existingBets = await _betRepository.GetByUserIdAsync(userId);
        var alreadyBet = existingBets.Any(b => b.MarketId == outcome.MarketId && b.Status == BetStatus.Active);
        if (alreadyBet)
            throw new Exception("Вы уже сделали ставку в этом рынке");

        // списываем баланс
        user.Balance -= amount;
        await _userRepository.UpdateAsync(user);

        // обновляем пул исхода
        outcome.TotalStaked += amount;
        await _outcomeRepository.UpdateAsync(outcome);

        // считаем шеры
        var shares = outcome.TotalStaked == 0 ? amount : amount / outcome.TotalStaked;

        // создаём ставку
        var bet = new Bet
        {
            UserId = userId,
            MarketId = outcome.MarketId,
            OutcomeId = outcomeId,
            Amount = amount,
            Shares = shares,
            Status = BetStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        await _betRepository.CreateAsync(bet);

        // записываем транзакцию
        await _transactionRepository.CreateAsync(new Transaction
        {
            UserId = userId,
            Type = TransactionType.Bet,
            Amount = -amount,
            Description = $"Ставка на \"{outcome.Title}\" в рынке \"{outcome.Market.Title}\"",
            CreatedAt = DateTime.UtcNow
        });

        return bet;
    }
}