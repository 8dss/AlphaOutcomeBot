using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Entities;

public class Bet
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public long UserId { get; set; }
    public Guid MarketId { get; set; }
    public Guid OutcomeId { get; set; }
    public decimal Amount { get; set; }
    public decimal Shares { get; set; }
    public BetStatus Status { get; set; } = BetStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public Market Market { get; set; } = null!;
    public Outcome Outcome { get; set; } = null!;
}