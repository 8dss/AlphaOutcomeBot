using AlphaOutcomeBot.Shared.Enums;

namespace AlphaOutcomeBot.Core.Entities;

public class Market
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public MarketStatus Status { get; set; } = MarketStatus.Open;
    public DateTime ResolutionDate { get; set; }
    public Guid? WinningOutcomeId { get; set; }
    public bool IsHidden { get; set; }
    public decimal LiquidityB { get; set; } = 100m;
    public string? OracleConfig { get; set; }
    public long? CreatorUserId { get; set; }
    public string? RawEvidence { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? LastResolutionAttemptAt { get; set; }
    public int ResolutionAttempts { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Outcome> Outcomes { get; set; } = new List<Outcome>();
    public ICollection<Bet> Bets { get; set; } = new List<Bet>();
}