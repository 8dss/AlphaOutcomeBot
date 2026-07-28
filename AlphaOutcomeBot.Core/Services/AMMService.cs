using AlphaOutcomeBot.Core.AMM;
using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Services;

public class AMMService : IAMMService
{
    private readonly IUnitOfWork _uow;
    private readonly IUserService _userService;

    public AMMService(IUnitOfWork uow, IUserService userService)
    {
        _uow = uow;
        _userService = userService;
    }

    public async Task<MarketPricesResult> GetMarketPricesAsync(Guid marketId)
    {
        var market = await _uow.Markets.GetByIdAsync(marketId);
        if (market == null)
            throw new Exception("Market not found");

        var outcomes = await _uow.Outcomes.GetByMarketIdAsync(marketId);
        var yesOutcome = outcomes.FirstOrDefault();
        var noOutcome = outcomes.Skip(1).FirstOrDefault();

        var yesShares = yesOutcome?.TotalStaked ?? 0;
        var noShares = noOutcome?.TotalStaked ?? 0;
        var b = market.LiquidityB;

        return new MarketPricesResult
        {
            YesPrice = AMMEngine.GetYesPrice(yesShares, noShares, b),
            NoPrice = AMMEngine.GetNoPrice(yesShares, noShares, b),
            YesShares = yesShares,
            NoShares = noShares
        };
    }

    public async Task<BuyResult> BuySharesAsync(long userId, Guid marketId, Guid outcomeId, decimal maxCost)
    {
        var market = await _uow.Markets.GetByIdAsync(marketId);
        if (market == null || market.Status != MarketStatus.Open)
            throw new Exception("Market not available for trading");

        if (DateTime.UtcNow >= market.ResolutionDate)
            throw new Exception("Market has expired");

        var user = await _userService.GetOrCreateUserAsync(userId, null, null);
        var balance = await _userService.GetBalanceAsync(userId);
        if (balance < maxCost)
            throw new Exception("Insufficient balance");

        var outcomes = await _uow.Outcomes.GetByMarketIdAsync(marketId);
        var isYes = outcomes.First()?.Id == outcomeId;
        var yesShares = isYes ? outcomes.First().TotalStaked : outcomes.Last().TotalStaked;
        var noShares = isYes ? outcomes.Last().TotalStaked : outcomes.First().TotalStaked;

        var maxShares = AMMEngine.GetMaxSharesForCostNewton(yesShares, noShares, market.LiquidityB, maxCost);
        var actualCost = AMMEngine.GetCostToBuy(yesShares, noShares, market.LiquidityB, maxShares);
        var fee = AMMEngine.CalculateFee(actualCost);
        var totalCost = actualCost + fee;

        if (totalCost > maxCost)
        {
            var ratio = maxCost / totalCost;
            var adjustedShares = maxShares * ratio;
            var adjustedCost = AMMEngine.GetCostToBuy(yesShares, noShares, market.LiquidityB, adjustedShares);
            var adjustedFee = AMMEngine.CalculateFee(adjustedCost);
            maxShares = adjustedShares;
            actualCost = adjustedCost;
            fee = adjustedFee;
            totalCost = actualCost + fee;
        }

        await _userService.WithdrawAsync(userId, totalCost);

        var outcome = outcomes.First(o => o.Id == outcomeId);
        outcome.TotalStaked += maxShares;
        await _uow.Outcomes.UpdateAsync(outcome);

        var position = await _uow.UserPositions.GetByUserAndOutcomeAsync(userId, outcomeId);
        if (position != null)
        {
            var totalShares = position.Shares + maxShares;
            var totalCostBasis = (position.Shares * position.AverageCost) + actualCost;
            position.Shares = totalShares;
            position.AverageCost = totalCostBasis / totalShares;
            position.UpdatedAt = DateTime.UtcNow;
            await _uow.UserPositions.UpdateAsync(position);
        }
        else
        {
            position = new UserPosition
            {
                UserId = userId,
                MarketId = marketId,
                OutcomeId = outcomeId,
                Shares = maxShares,
                AverageCost = actualCost / maxShares,
            };
            await _uow.UserPositions.AddAsync(position);
        }

        var transaction = new Transaction
        {
            UserId = userId,
            MarketId = marketId,
            Amount = -totalCost,
            Type = TransactionType.Bet,
            Description = $"Bought {maxShares:F3} shares of {outcome.Title}",
        };
        await _uow.Transactions.AddAsync(transaction);
        await _uow.SaveChangesAsync();

        return new BuyResult
        {
            SharesBought = maxShares,
            Cost = actualCost,
            Fee = fee,
            RemainingBalance = balance - totalCost
        };
    }

    public async Task<SellResult> SellSharesAsync(long userId, Guid marketId, Guid outcomeId, decimal shares)
    {
        var market = await _uow.Markets.GetByIdAsync(marketId);
        if (market == null || market.Status != MarketStatus.Open)
            throw new Exception("Market not available for trading");

        var position = await _uow.UserPositions.GetByUserAndOutcomeAsync(userId, outcomeId);
        if (position == null || position.Shares < shares)
            throw new Exception("Insufficient shares");

        var outcomes = await _uow.Outcomes.GetByMarketIdAsync(marketId);
        var isYes = outcomes.First()?.Id == outcomeId;
        var yesShares = isYes ? outcomes.First().TotalStaked : outcomes.Last().TotalStaked;
        var noShares = isYes ? outcomes.Last().TotalStaked : outcomes.First().TotalStaked;

        var proceeds = AMMEngine.GetProceedsFromSell(yesShares, noShares, market.LiquidityB, shares);
        var fee = AMMEngine.CalculateFee(proceeds);
        var netProceeds = proceeds - fee;

        await _userService.DepositAsync(userId, netProceeds);

        var outcome = outcomes.First(o => o.Id == outcomeId);
        outcome.TotalStaked -= shares;
        await _uow.Outcomes.UpdateAsync(outcome);

        position.Shares -= shares;
        position.UpdatedAt = DateTime.UtcNow;
        if (position.Shares <= 0)
            position.Shares = 0;
        await _uow.UserPositions.UpdateAsync(position);

        var transaction = new Transaction
        {
            UserId = userId,
            MarketId = marketId,
            Amount = netProceeds,
            Type = Shared.Enums.TransactionType.Payout,
            Description = $"Sold {shares:F3} shares of {outcome.Title}",
        };
        await _uow.Transactions.AddAsync(transaction);
        await _uow.SaveChangesAsync();

        return new SellResult
        {
            SharesSold = shares,
            Proceeds = netProceeds,
            Fee = fee,
        };
    }
}
