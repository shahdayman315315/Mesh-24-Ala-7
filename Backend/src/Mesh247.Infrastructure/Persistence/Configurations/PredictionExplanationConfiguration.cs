using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mesh247.Infrastructure.Persistence.Configurations;

public sealed class PredictionExplanationConfiguration : IEntityTypeConfiguration<PredictionExplanation>
{
    public void Configure(EntityTypeBuilder<PredictionExplanation> builder)
    {
        builder.ToTable("PredictionExplanations");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.PredictionId)
            .IsRequired();

        builder.Property(e => e.FeatureName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.ShapValue)
            .IsRequired();

        builder.Property(e => e.Direction)
            .IsRequired()
            .HasConversion(
                v => ToContractString(v),
                v => FromContractString(v))
            .HasMaxLength(50);

        builder.Property(e => e.DisplayOrder)
            .IsRequired();

        builder.HasIndex(e => new { e.PredictionId, e.DisplayOrder });

        builder.HasOne(e => e.Prediction)
            .WithMany(p => p.Explanations)
            .HasForeignKey(e => e.PredictionId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static string ToContractString(ExplanationDirection direction) => direction switch
    {
        ExplanationDirection.IncreasesPrediction => "increases_prediction",
        ExplanationDirection.DecreasesPrediction => "decreases_prediction",
        ExplanationDirection.NoEffect => "no_effect",
        _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unsupported explanation direction.")
    };

    private static ExplanationDirection FromContractString(string value) => value switch
    {
        "increases_prediction" => ExplanationDirection.IncreasesPrediction,
        "decreases_prediction" => ExplanationDirection.DecreasesPrediction,
        "no_effect" => ExplanationDirection.NoEffect,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unsupported explanation direction value.")
    };
}
