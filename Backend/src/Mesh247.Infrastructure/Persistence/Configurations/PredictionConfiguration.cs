using Mesh247.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mesh247.Infrastructure.Persistence.Configurations;

public sealed class PredictionConfiguration : IEntityTypeConfiguration<Prediction>
{
    public void Configure(EntityTypeBuilder<Prediction> builder)
    {
        builder.ToTable("Predictions");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.CheckInId)
            .IsRequired();

        builder.Property(p => p.BurnRateScore)
            .IsRequired();

        builder.Property(p => p.RiskLevel)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(p => p.ModelName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.ModelVersion)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(p => p.ExplanationStatus)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(p => p.ModelNote)
            .HasMaxLength(500);

        builder.Property(p => p.ImputedFeatures)
            .IsRequired()
            .HasColumnType("nvarchar(max)")
            .HasDefaultValue("[]");

        builder.Property(p => p.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(p => p.CheckInId)
            .IsUnique();

        builder.HasOne(p => p.CheckIn)
            .WithOne(c => c.Prediction)
            .HasForeignKey<Prediction>(p => p.CheckInId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
