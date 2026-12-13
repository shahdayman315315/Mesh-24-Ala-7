using Mesh247.Application.Dtos.Dashboard;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;

namespace Mesh247.Application.Interfaces.Repositories;

public sealed record CheckInHistoryReadModel(
    Guid CheckInId,
    DateTime SubmittedAtUtc,
    double MentalFatigueScore,
    int ResourceAllocation,
    ProcessingStatus ProcessingStatus,
    double? BurnRateScore,
    RiskLevel? RiskLevel,
    string? TopFactorFeatureName);

public interface ICheckInRepository : IRepository<CheckIn>
{
    Task<(IReadOnlyList<CheckInHistoryReadModel> Items, int TotalCount)> GetPagedByUserIdAsync(
        string userId,
        ProcessingStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<CheckIn?> GetByIdAndUserIdWithSnapshotAsync(
        Guid checkInId,
        string userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically transitions a Failed CheckIn (owned by <paramref name="userId"/>,
    /// without an existing Prediction, and below <paramref name="maxAttempts"/>)
    /// to Processing and increments AttemptCount. Returns the updated CheckIn if
    /// claimed, or null if the transition predicate was not met.
    /// </summary>
    Task<CheckIn?> TryClaimRetryAsync(
        Guid checkInId,
        string userId,
        int maxAttempts,
        DateTime attemptStartedUtc,
        CancellationToken cancellationToken = default);

    Task<DashboardLatestCheckInDto?> GetLatestCheckInForDashboardAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DashboardPredictionSummaryDto>> GetLatestCompletedPredictionsForDashboardAsync(
        string userId,
        int count,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsForUserOnDateAsync(
        string userId,
        DateOnly submissionDateLocal,
        DateTime dayStartUtc,
        DateTime dayEndUtc,
        CancellationToken cancellationToken = default);
}
