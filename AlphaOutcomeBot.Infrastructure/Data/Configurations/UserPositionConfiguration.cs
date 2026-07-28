using AlphaOutcomeBot.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AlphaOutcomeBot.Infrastructure.Data.Configurations;

public class UserPositionConfiguration : IEntityTypeConfiguration<UserPosition>
{
    public void Configure(EntityTypeBuilder<UserPosition> builder)
    {
        builder.HasKey(p => p.Id);

        builder.HasIndex(p => new { p.UserId, p.OutcomeId }).IsUnique();

        builder.Property(p => p.Shares).HasColumnType("decimal(18,4)");
        builder.Property(p => p.AverageCost).HasColumnType("decimal(18,8)");

        builder.HasOne(p => p.User)
            .WithMany()
            .HasForeignKey(p => p.UserId);

        builder.HasOne(p => p.Market)
            .WithMany()
            .HasForeignKey(p => p.MarketId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Outcome)
            .WithMany()
            .HasForeignKey(p => p.OutcomeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
