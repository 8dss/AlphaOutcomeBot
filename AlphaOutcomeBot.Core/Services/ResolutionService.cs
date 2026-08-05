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
    private readonly IOracleService _oracleService;

    private const decimal CommissionRate = 0.05m;
    private const long AdminChatId = 782434296;

    // буфер: не трогаем рынок сразу в дедлайн — источники данных публикуют итог с задержкой
    private static readonly TimeSpan ResolutionBuffer = TimeSpan.FromMinutes(2);
    private const int MaxResolutionAttempts = 5;

    public ResolutionService(
        IMarketRepository marketRepository,
        IBetRepository betRepository,
        IUserRepository userRepository,
        ITransactionRepository transactionRepository,
        INotificationService notificationService,
        IOracleService oracleService)
    {
        _marketRepository = marketRepository;
        _betRepository = betRepository;
        _userRepository = userRepository;
        _transactionRepository = transactionRepository;
        _notificationService = notificationService;
        _oracleService = oracleService;
    }

    /// <summary>Рынки, которые пора резолвить (включая упавшие — ретро-резолв после рестарта).</summary>
    public async Task<List<Market>> GetPendingResolutionAsync()
    {
        var now = DateTime.UtcNow;
        var candidates = await _marketRepository.GetPendingResolutionAsync(now);

        return candidates
            .Where(m =>
            {
                // рынки без оракула резолвятся вручную
                if (string.IsNullOrEmpty(m.OracleConfig))
                    return false;

                // буфер после дедлайна
                if (m.ResolutionDate + ResolutionBuffer > now)
                    return false;

                // backoff: после N-й неудачи ждём min(2^N минут, 1 час)
                if (m.Status == MarketStatus.ResolutionFailed)
                {
                    if (m.ResolutionAttempts >= MaxResolutionAttempts)
                        return false;
                    if (m.LastResolutionAttemptAt.HasValue)
                    {
                        var backoff = TimeSpan.FromMinutes(Math.Min(Math.Pow(2, m.ResolutionAttempts), 60));
                        if (m.LastResolutionAttemptAt.Value + backoff > now)
                            return false;
                    }
                }

                return true;
            })
            .ToList();
    }

    public async Task<(bool Resolved, string Message)> TryAutoResolveAsync(Market market)
    {
        if (market.Status == MarketStatus.Resolved)
            return (false, "Already resolved");

        if (string.IsNullOrEmpty(market.OracleConfig))
            return (false, "No oracle config, resolve manually");

        // 1. Помечаем PENDING — защита от повторного захвата при рестарте/нескольких воркерах
        if (market.Status != MarketStatus.ResolutionPending)
        {
            market.Status = MarketStatus.ResolutionPending;
            market.LastResolutionAttemptAt = DateTime.UtcNow;
            await _marketRepository.UpdateAsync(market);
        }

        // 2. Спрашиваем факт у оракула
        OracleResult result;
        try
        {
            result = await _oracleService.CheckAsync(market);
        }
        catch (Exception ex)
        {
            return await FailAsync(market, $"Oracle exception: {ex.Message}");
        }

        if (!result.Success)
            return await FailAsync(market, result.Error ?? "Oracle failed");

        if (result.YesWins == null)
            return await FailAsync(market, "Oracle returned no result");

        // 3. Фиксируем исход
        var yesOutcome = market.Outcomes.FirstOrDefault();
        var noOutcome = market.Outcomes.Skip(1).FirstOrDefault();
        if (yesOutcome == null || noOutcome == null)
            return await FailAsync(market, "Invalid outcomes");

        var winningId = result.YesWins.Value ? yesOutcome.Id : noOutcome.Id;
        await ResolveMarketAsync(market.Id, winningId, result.Evidence);

        var outcomeName = result.YesWins.Value ? "Да" : "Нет";
        return (true, $"Auto-resolved: {outcomeName} wins (price: ${result.CurrentPrice})");
    }

    private async Task<(bool, string)> FailAsync(Market market, string error)
    {
        market.Status = MarketStatus.ResolutionFailed;
        market.ResolutionAttempts++;
        market.LastResolutionAttemptAt = DateTime.UtcNow;
        await _marketRepository.UpdateAsync(market);

        if (market.ResolutionAttempts >= MaxResolutionAttempts)
        {
            await _notificationService.SendAsync(AdminChatId,
                $"⚠️ Рынок \"{market.Title}\" не удалось резолвить после {MaxResolutionAttempts} попыток.\n" +
                $"Ошибка: {error}\n" +
                $"Резолв вручную: админ-меню.");
        }

        return (false, $"Resolution failed (attempt {market.ResolutionAttempts}): {error}");
    }

    public async Task ResolveMarketAsync(Guid marketId, Guid winningOutcomeId)
        => await ResolveMarketAsync(marketId, winningOutcomeId, null);

    private async Task ResolveMarketAsync(Guid marketId, Guid winningOutcomeId, string? evidence)
    {
        var market = await _marketRepository.GetByIdAsync(marketId);
        if (market is null) throw new Exception("Рынок не найден");

        if (market.Status == MarketStatus.Resolved)
            throw new Exception("Рынок уже закрыт");

        var winningOutcome = market.Outcomes.FirstOrDefault(o => o.Id == winningOutcomeId);
        if (winningOutcome is null) throw new Exception("Исход не найден");

        var allBets = await _betRepository.GetByMarketIdAsync(marketId);
        var betsStillActive = allBets.Where(b => b.Status == BetStatus.Active).ToList();

        // 1. Сначала фиксируем статус рынка — при краше после этого шага повторной выплаты не будет
        market.Status = MarketStatus.Resolved;
        market.WinningOutcomeId = winningOutcomeId;
        market.ResolvedAt = DateTime.UtcNow;
        market.RawEvidence = evidence;
        await _marketRepository.UpdateAsync(market);

        if (betsStillActive.Count == 0)
            return;

        // 2. Выплаты
        var totalPool = market.Outcomes.Sum(o => o.TotalStaked);
        var winningPool = winningOutcome.TotalStaked;

        foreach (var bet in betsStillActive)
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

                await _notificationService.SendAsync(bet.UserId,
                    $"😔 Ты проиграл\n\n" +
                    $"Рынок: {market.Title}\n" +
                    $"Победил: {winningOutcome.Title}\n" +
                    $"Списано: ${bet.Amount:F2}");
            }

            await _betRepository.UpdateAsync(bet);
        }
    }
}
