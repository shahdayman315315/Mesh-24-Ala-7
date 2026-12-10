using System.ComponentModel.DataAnnotations;

namespace Mesh247.Application.Common.Options;

public sealed class RiskClassificationOptions
{
    public const string SectionName = "RiskClassification";

    [Range(0.0, 1.0)]
    public double LowMaximum { get; set; } = 0.33;

    [Range(0.0, 1.0)]
    public double ModerateMaximum { get; set; } = 0.66;

    public bool IsValid() =>
        double.IsFinite(LowMaximum) &&
        double.IsFinite(ModerateMaximum) &&
        LowMaximum >= 0.0 &&
        ModerateMaximum <= 1.0 &&
        LowMaximum < ModerateMaximum;
}
