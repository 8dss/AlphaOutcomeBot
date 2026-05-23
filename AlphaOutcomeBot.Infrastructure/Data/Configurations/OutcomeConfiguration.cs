using AlphaOutcomeBot.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AlphaOutcomeBot.Infrastructure.Data.Configurations;

public class OutcomeConfiguration : IEntityTypeConfiguration<Outcome>
{
    public void Configure(EntityTypeBuilder<Outcome> builder)
    {
        builder.HasKey(o => o.Id);

        builder.Property(o => o.Title)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(o => o.TotalStaked)
            .HasPrecision(18, 4);

        builder.HasMany(o => o.Bets)
            .WithOne(b => b.Outcome)
            .HasForeignKey(b => b.OutcomeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}