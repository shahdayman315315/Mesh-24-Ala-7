using Mesh247.Domain.Common;
using Mesh247.Domain.Enums;

namespace Mesh247.Domain.Entities;

public class PredictionExplanation : BaseEntity
{
    private double _shapValue;

    public Guid PredictionId { get; set; }

    public string FeatureName { get; set; } = string.Empty;

    public double ShapValue
    {
        get => _shapValue;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    "ShapValue must be a finite numeric value.");
            }

            _shapValue = value;
        }
    }

    public ExplanationDirection Direction { get; set; }

    public int DisplayOrder { get; set; }

    public Prediction Prediction { get; set; } = null!;
}
