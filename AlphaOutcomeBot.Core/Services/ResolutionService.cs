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
    private readonly INotificationService _notificationService;

    private const decimal CommissionRate = 0.05m;

    public async Task<List<Market>> GetExpiredMarketsAsync()
    {
        var all = await _marketRepository.GetAllAsync(MarketStatus.Open);
        return all.Where(m => m.ResolutionDate <= DateTime.UtcNow).ToList();
    }

    public ResolutionService(
        IMarketRepository marketRepository,
        IBetRepository betRepository,
        IUserRepository userRepository,
        ITransactionRepository transactionRepository,
        INotificationService notificationService)
    {
        _marketRepository = marketRepository;
        _betRepository = betRepository;
        _userRepository = userRepository;
        _transactionRepository = transactionRepository;
        _notificationService = notificationService;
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

        var allBets = await _betRepository.GetByMarketIdAsync(marketId);

        foreach (var bet in allBets)
        {
            if (bet.OutcomeId == winningOutcomeId)
            {
                var payout = winningPool == 0 ? 0
                    : (bet.Amount / winningPool) * totalPool * (1 - CommissionRate);

                var user = await _userRepository.GetByIdAsync(bet.UserId);
                if (user is not null)
                {
                    user.Balance += payout;
                    await _userRepository.UpdateAsync(user);

                    await _transactionRepository.CreateAsync(new Core.Entities.Transaction
                    {
                        UserId = bet.UserId,
                        Type = TransactionType.Payout,
                        Amount = payout,
                        Description = $"Выигрыш в рынке \"{market.Title}\"",
                        CreatedAt = DateTime.UtcNow
                    });
                }

                bet.Status = BetStatus.Won;

                await _notificationService.SendAsync(bet.UserId,
                    $"🎉 Ты выиграл!\n\n" +
                    $"Рынок: {market.Title}\n" +
                    $"Твой исход: {winningOutcome.Title}\n" +
                    $"Ставка: ${bet.Amount:F2}\n" +
                    $"Выплата: ${payout:F2}");
            }
            else
            {
                bet.Status = BetStatus.Lost;

                var losingOutcome = market.Outcomes.First(o => o.Id == bet.OutcomeId);

                await _notificationService.SendAsync(bet.UserId,
                    $"😔 Ты проиграл\n\n" +
                    $"Рынок: {market.Title}\n" +
                    $"Твой исход: {losingOutcome.Title}\n" +
                    $"Победил: {winningOutcome.Title}\n" +
                    $"Списано: ${bet.Amount:F2}");
            }

            await _betRepository.UpdateAsync(bet);
        }

        market.Status = MarketStatus.Resolved;
        market.WinningOutcomeId = winningOutcomeId;
        await _marketRepository.UpdateAsync(market);
    }
}