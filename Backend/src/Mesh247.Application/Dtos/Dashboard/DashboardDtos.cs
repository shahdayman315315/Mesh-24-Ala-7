namespace Mesh247.Application.Dtos.Dashboard;

public sealed record DashboardLatestCheckInDto(
    Guid CheckInId,
    DateTime SubmittedAtUtc,
    string ProcessingStatus,
    int AttemptCount,
    string? LastErrorCode);

public sealed record DashboardPredictionSummaryDto(
    Guid CheckInId,
    DateTime SubmittedAtUtc,
    double BurnRateScore,
    string RiskLevel,
    string ModelName,
    string ModelVersion);

public sealed record DashboardResponseDto(
    DashboardLatestCheckInDto? LatestCheckIn,
    DashboardPredictionSummaryDto? LatestPrediction,
    DashboardPredictionSummaryDto? PreviousPrediction,
    double? BurnRateScoreDifference);
