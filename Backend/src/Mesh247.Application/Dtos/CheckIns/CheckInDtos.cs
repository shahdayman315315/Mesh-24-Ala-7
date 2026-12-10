namespace Mesh247.Application.Dtos.CheckIns;

public sealed record SubmitCheckInRequestDto(
    double MentalFatigueScore,
    int ResourceAllocation);

public sealed record CheckInProfileSnapshotDto(
    string Gender,
    string CompanyType,
    int Designation,
    decimal WorkHoursPerDay,
    string WfhSetupAvailable,
    DateTime CapturedAtUtc);

public sealed record PredictionExplanationDto(
    string Feature,
    string DisplayName,
    double ShapValue,
    string Direction,
    int DisplayOrder);

public sealed record PredictionResponseDto(
    double BurnRateScore,
    string RiskLevel,
    string ModelName,
    string ModelVersion,
    string ExplanationStatus,
    IReadOnlyList<PredictionExplanationDto> Explanations,
    IReadOnlyList<string> ImputedFeatures,
    string? ModelNote,
    DateTime CreatedAtUtc);

public sealed record CheckInResponseDto(
    Guid CheckInId,
    DateTime SubmittedAtUtc,
    double MentalFatigueScore,
    int ResourceAllocation,
    string ProcessingStatus,
    int AttemptCount,
    string? LastErrorCode,
    CheckInProfileSnapshotDto ProfileSnapshot,
    PredictionResponseDto? Prediction);

public sealed record CheckInHistoryItemDto(
    Guid CheckInId,
    DateTime SubmittedAtUtc,
    double MentalFatigueScore,
    int ResourceAllocation,
    string ProcessingStatus,
    double? BurnRateScore,
    string? RiskLevel,
    string? TopFactor,
    string? TopFactorDisplayName);
