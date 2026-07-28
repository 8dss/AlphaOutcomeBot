namespace AlphaOutcomeBot.Core.Interfaces.Services;

public class MarketPricesResult
{
    public decimal YesPrice { get; set; }
    public decimal NoPrice { get; set; }
    public decimal YesShares { get; set; }
    public decimal NoShares { get; set; }
}

public class BuyResult
{
    public decimal SharesBought { get; set; }
    public decimal Cost { get; set; }
    public decimal Fee { get; set; }
    public decimal RemainingBalance { get; set; }
}

public class SellResult
{
    public decimal SharesSold { get; set; }
    public decimal Proceeds { get; set; }
    public decimal Fee { get; set; }
}

public interface IAMMService
{
    Task<MarketPricesResult> GetMarketPricesAsync(Guid marketId);
    Task<BuyResult> BuySharesAsync(long userId, Guid marketId, Guid outcomeId, decimal maxCost);
    Task<SellResult> SellSharesAsync(long userId, Guid marketId, Guid outcomeId, decimal shares);
}
