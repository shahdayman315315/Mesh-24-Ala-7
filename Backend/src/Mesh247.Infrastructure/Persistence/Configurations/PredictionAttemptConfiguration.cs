using Mesh247.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mesh247.Infrastructure.Persistence.Configurations;

public sealed class PredictionAttemptConfiguration : IEntityTypeConfiguration<PredictionAttempt>
{
    public void Configure(EntityTypeBuilder<PredictionAttempt> builder)
    {
        builder.ToTable("PredictionAttempts", table =>
        {
            table.HasCheckConstraint(
                "CK_PredictionAttempts_AttemptNumber",
                "[AttemptNumber] >= 1");
        });

        builder.HasKey(a => a.Id);

        builder.Property(a => a.CheckInId)
            .IsRequired();

        builder.Property(a => a.AttemptNumber)
            .IsRequired();

        builder.Property(a => a.StartedAtUtc)
            .IsRequired();

        builder.Property(a => a.Outcome)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(a => a.ErrorCode)
            .HasMaxLength(100);

        builder.Property(a => a.ModelName)
            .HasMaxLength(100);

        builder.Property(a => a.ModelVersion)
            .HasMaxLength(50);

        builder.HasIndex(a => new { a.CheckInId, a.AttemptNumber })
            .IsUnique();

        builder.HasOne(a => a.CheckIn)
            .WithMany(c => c.PredictionAttempts)
            .HasForeignKey(a => a.CheckInId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
