using Mesh247.Domain.Enums;

namespace Mesh247.Application.Interfaces.Services;

public interface IRiskClassifier
{
    RiskLevel Classify(double burnRateScore);

    bool TryClassify(double burnRateScore, out RiskLevel riskLevel);
}
