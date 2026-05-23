namespace AlphaOutcomeBot.Core.Entities;

public class Outcome
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MarketId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal TotalStaked { get; set; } = 0;

    public Market Market { get; set; } = null!;
    public ICollection<Bet> Bets { get; set; } = new List<Bet>();
}