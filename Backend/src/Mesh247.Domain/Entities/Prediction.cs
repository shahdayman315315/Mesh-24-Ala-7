using Mesh247.Domain.Common;
using Mesh247.Domain.Enums;

namespace Mesh247.Domain.Entities;

public class Prediction : BaseEntity
{
    private double _burnRateScore;

    public Guid CheckInId { get; set; }

    public double BurnRateScore
    {
        get => _burnRateScore;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    "BurnRateScore must be a finite numeric value.");
            }

            _burnRateScore = value;
        }
    }

    public RiskLevel RiskLevel { get; set; } = RiskLevel.Unclassified;

    public string ModelName { get; set; } = string.Empty;

    public string ModelVersion { get; set; } = string.Empty;

    public string ExplanationStatus { get; set; } = string.Empty;

    public string? ModelNote { get; set; }

    public string ImputedFeatures { get; set; } = "[]";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public CheckIn CheckIn { get; set; } = null!;

    public ICollection<PredictionExplanation> Explanations { get; set; } = new List<PredictionExplanation>();
}
