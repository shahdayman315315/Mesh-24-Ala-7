using Mesh247.Application.Common.Options;
using Mesh247.Application.Interfaces.Services;
using Mesh247.Domain.Enums;
using Microsoft.Extensions.Options;

namespace Mesh247.Infrastructure.Services.RiskClassification;

public sealed class RiskClassifier : IRiskClassifier
{
    private readonly double _lowMaximum;
    private readonly double _moderateMaximum;

    public RiskClassifier(IOptions<RiskClassificationOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var value = options.Value ?? throw new ArgumentNullException(nameof(options));

        if (!value.IsValid())
        {
            throw new InvalidOperationException(
                "RiskClassification thresholds are invalid. Ensure LowMaximum >= 0, ModerateMaximum <= 1, and LowMaximum < ModerateMaximum.");
        }

        _lowMaximum = value.LowMaximum;
        _moderateMaximum = value.ModerateMaximum;
    }

    public RiskLevel Classify(double burnRateScore)
    {
        if (!TryClassify(burnRateScore, out var riskLevel))
        {
            throw new ArgumentOutOfRangeException(
                nameof(burnRateScore),
                burnRateScore,
                "BurnRateScore must be a finite numeric value between 0.0 and 1.0 inclusive.");
        }

        return riskLevel;
    }

    public bool TryClassify(double burnRateScore, out RiskLevel riskLevel)
    {
        if (!double.IsFinite(burnRateScore) || burnRateScore < 0.0 || burnRateScore > 1.0)
        {
            riskLevel = RiskLevel.Unclassified;
            return false;
        }

        if (burnRateScore <= _lowMaximum)
        {
            riskLevel = RiskLevel.Low;
            return true;
        }

        if (burnRateScore <= _moderateMaximum)
        {
            riskLevel = RiskLevel.Moderate;
            return true;
        }

        riskLevel = RiskLevel.High;
        return true;
    }
}
