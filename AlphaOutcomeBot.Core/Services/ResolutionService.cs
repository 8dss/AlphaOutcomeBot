using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Services;

public class ResolutionService : IResolutionService
{
    private readonly IMarketRepository _marketRepository;
    private readonly IBetRepository _betRepository;
    private readonly IUserRepository _userRepository;
    private readonly ITransactionRepository _transactionRepository;

    private const decimal CommissionRate = 0.05m;

    public ResolutionService(
        IMarketRepository marketRepository,
        IBetRepository betRepository,
        IUserRepository userRepository,
        ITransactionRepository transactionRepository)
    {
        _marketRepository = marketRepository;
        _betRepository = betRepository;
        _userRepository = userRepository;
        _transactionRepository = transactionRepository;
    }

    public async Task ResolveMarketAsync(Guid marketId, Guid winningOutcomeId)
    {
        var market = await _marketRepository.GetByIdAsync(marketId);
        if (market is null) throw new Exception("Рынок не найден");

        if (market.Status != MarketStatus.Open)
            throw new Exception("Рынок уже закрыт");

        var winningOutcome = market.Outcomes.FirstOrDefault(o => o.Id == winningOutcomeId);
        if (winningOutcome is null) throw new Exception("Исход не найден");

        var totalPool = market.Outcomes.Sum(o => o.TotalStaked);
        var winningPool = winningOutcome.TotalStaked;

        // находим все выигрышные ставки
        var winningBets = await _betRepository.GetByMarketIdAsync(marketId);
        var winners = winningBets.Where(b => b.OutcomeId == winningOutcomeId).ToList();

        foreach (var bet in winningBets)
        {
            if (bet.OutcomeId == winningOutcomeId)
            {
                // считаем выплату
                var payout = winningPool == 0 ? 0
                    : (bet.Amount / winningPool) * totalPool * (1 - CommissionRate);

                var user = await _userRepository.GetByIdAsync(bet.UserId);
                if (user is not null)
                {
                    user.Balance += payout;
                    await _userRepository.UpdateAsync(user);

                    await _transactionRepository.CreateAsync(new Transaction
                    {
                        UserId = bet.UserId,
                        Type = TransactionType.Payout,
                        Amount = payout,
                        Description = $"Выигрыш в рынке \"{market.Title}\"",
                        CreatedAt = DateTime.UtcNow
                    });
                }

                bet.Status = BetStatus.Won;
            }
            else
            {
                bet.Status = BetStatus.Lost;
            }

            await _betRepository.UpdateAsync(bet);
        }

        // закрываем рынок
        market.Status = MarketStatus.Resolved;
        market.WinningOutcomeId = winningOutcomeId;
        await _marketRepository.UpdateAsync(market);
    }
}