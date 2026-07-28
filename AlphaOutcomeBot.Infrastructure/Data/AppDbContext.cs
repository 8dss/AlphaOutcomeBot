using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;

namespace AlphaOutcomeBot.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Market> Markets { get; set; }
    public DbSet<Outcome> Outcomes { get; set; }
    public DbSet<Bet> Bets { get; set; }
    public DbSet<Transaction> Transactions { get; set; }
    public DbSet<UserPosition> UserPositions { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfiguration(new UserConfiguration());
        builder.ApplyConfiguration(new MarketConfiguration());
        builder.ApplyConfiguration(new OutcomeConfiguration());
        builder.ApplyConfiguration(new BetConfiguration());
        builder.ApplyConfiguration(new TransactionConfiguration());
        builder.ApplyConfiguration(new UserPositionConfiguration());
    }
}