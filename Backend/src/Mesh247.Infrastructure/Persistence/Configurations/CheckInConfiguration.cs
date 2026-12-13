using Mesh247.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mesh247.Infrastructure.Persistence.Configurations;

public sealed class CheckInConfiguration : IEntityTypeConfiguration<CheckIn>
{
    public void Configure(EntityTypeBuilder<CheckIn> builder)
    {
        builder.ToTable("CheckIns", table =>
        {
            table.HasCheckConstraint(
                "CK_CheckIns_MentalFatigueScore",
                "[MentalFatigueScore] >= 0 AND [MentalFatigueScore] <= 10");

            table.HasCheckConstraint(
                "CK_CheckIns_ResourceAllocation",
                "[ResourceAllocation] >= 1 AND [ResourceAllocation] <= 10");

            table.HasCheckConstraint(
                "CK_CheckIns_AttemptCount",
                "[AttemptCount] >= 0");
        });

        builder.HasKey(c => c.Id);

        builder.Property(c => c.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(c => c.SubmittedAtUtc)
            .IsRequired();

        builder.Property(c => c.SubmissionDateLocal)
            .HasColumnType("date");

        builder.Property(c => c.MentalFatigueScore)
            .IsRequired();

        builder.Property(c => c.ResourceAllocation)
            .IsRequired();

        builder.Property(c => c.ProcessingStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(c => c.AttemptCount)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(c => c.LastErrorCode)
            .HasMaxLength(100);

        builder.Property(c => c.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(c => new { c.UserId, c.SubmittedAtUtc })
            .IsDescending(false, true);

        builder.HasIndex(c => new { c.UserId, c.SubmissionDateLocal })
            .IsUnique()
            .HasFilter("[SubmissionDateLocal] IS NOT NULL");

        builder.HasIndex(c => new { c.ProcessingStatus, c.SubmittedAtUtc });

        builder.HasOne(c => c.User)
            .WithMany(u => u.CheckIns)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
