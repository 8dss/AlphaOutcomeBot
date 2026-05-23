using AlphaOutcomeBot.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AlphaOutcomeBot.Infrastructure.Data.Configurations;

public class BetConfiguration : IEntityTypeConfiguration<Bet>
{
    public void Configure(EntityTypeBuilder<Bet> builder)
    {
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Amount)
            .HasPrecision(18, 4);

        builder.Property(b => b.Shares)
            .HasPrecision(18, 8);

        builder.Property(b => b.Status)
            .HasConversion<string>();

        builder.HasIndex(b => new { b.UserId, b.MarketId });

        builder.HasOne(b => b.User)
            .WithMany(u => u.Bets)
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}