using AlphaOutcomeBot.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AlphaOutcomeBot.Infrastructure.Data.Configurations;

public class MarketConfiguration : IEntityTypeConfiguration<Market>
{
    public void Configure(EntityTypeBuilder<Market> builder)
    {
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Title)
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(m => m.Description)
            .HasMaxLength(1000);

        builder.Property(m => m.Status)
            .HasConversion<string>();

        builder.Property(m => m.RawEvidence);

        builder.Property(m => m.LiquidityB)
            .HasPrecision(18, 4);

        builder.HasMany(m => m.Outcomes)
            .WithOne(o => o.Market)
            .HasForeignKey(o => o.MarketId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(m => m.Bets)
            .WithOne(b => b.Market)
            .HasForeignKey(b => b.MarketId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}