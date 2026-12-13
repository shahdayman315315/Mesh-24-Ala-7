using Mesh247.Application.Dtos.Dashboard;
using Mesh247.Application.Interfaces.Repositories;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;
using Mesh247.Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Mesh247.Infrastructure.Persistence.Repositories;

public class CheckInRepository : Repository<CheckIn>, ICheckInRepository
{
    public CheckInRepository(ApplicationDbContext dbContext)
        : base(dbContext)
    {
    }

    public async Task<(IReadOnlyList<CheckInHistoryReadModel> Items, int TotalCount)> GetPagedByUserIdAsync(
        string userId,
        ProcessingStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<CheckIn> query = DbSet
            .AsNoTracking()
            .Where(c => c.UserId == userId);

        if (status.HasValue)
        {
            query = query.Where(c => c.ProcessingStatus == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(c => c.SubmittedAtUtc)
            .ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CheckInHistoryReadModel(
                c.Id,
                c.SubmittedAtUtc,
                c.MentalFatigueScore,
                c.ResourceAllocation,
                c.ProcessingStatus,
                c.Prediction != null ? c.Prediction.BurnRateScore : (double?)null,
                c.Prediction != null ? c.Prediction.RiskLevel : (RiskLevel?)null,
                c.Prediction == null
                    ? null
                    : c.Prediction.Explanations
                        .Where(e => e.ShapValue != 0.0)
                        .OrderByDescending(e => Math.Abs(e.ShapValue))
                        .ThenBy(e => e.DisplayOrder)
                        .Select(e => e.FeatureName)
                        .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<CheckIn?> GetByIdAndUserIdWithSnapshotAsync(
        Guid checkInId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(c => c.ProfileSnapshot)
            .Include(c => c.Prediction)
                .ThenInclude(p => p!.Explanations)
            .AsSplitQuery()
            .FirstOrDefaultAsync(
                c => c.Id == checkInId && c.UserId == userId,
                cancellationToken);
    }

    public async Task<CheckIn?> TryClaimRetryAsync(
        Guid checkInId,
        string userId,
        int maxAttempts,
        DateTime attemptStartedUtc,
        CancellationToken cancellationToken = default)
    {
        var rowsAffected = await DbSet
            .Where(c =>
                c.Id == checkInId &&
                c.UserId == userId &&
                c.ProcessingStatus == ProcessingStatus.Failed &&
                c.AttemptCount < maxAttempts &&
                c.Prediction == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(c => c.ProcessingStatus, ProcessingStatus.Processing)
                    .SetProperty(c => c.AttemptCount, c => c.AttemptCount + 1)
                    .SetProperty(c => c.LastProcessingAttemptAtUtc, attemptStartedUtc),
                cancellationToken);

        if (rowsAffected == 0)
        {
            return null;
        }

        return await DbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(
                c => c.Id == checkInId && c.UserId == userId,
                cancellationToken);
    }

    public async Task<DashboardLatestCheckInDto?> GetLatestCheckInForDashboardAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var item = await DbSet
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.SubmittedAtUtc)
            .ThenByDescending(c => c.Id)
            .Select(c => new
            {
                c.Id,
                c.SubmittedAtUtc,
                c.ProcessingStatus,
                c.AttemptCount,
                c.LastErrorCode
            })
            .FirstOrDefaultAsync(cancellationToken);

        return item is null
            ? null
            : new DashboardLatestCheckInDto(
                item.Id,
                DateTime.SpecifyKind(item.SubmittedAtUtc, DateTimeKind.Utc),
                item.ProcessingStatus.ToString(),
                item.AttemptCount,
                item.LastErrorCode);
    }

    public async Task<IReadOnlyList<DashboardPredictionSummaryDto>> GetLatestCompletedPredictionsForDashboardAsync(
        string userId,
        int count,
        CancellationToken cancellationToken = default)
    {
        var items = await DbSet
            .AsNoTracking()
            .Where(c =>
                c.UserId == userId &&
                c.ProcessingStatus == ProcessingStatus.Completed &&
                c.Prediction != null)
            .OrderByDescending(c => c.SubmittedAtUtc)
            .ThenByDescending(c => c.Id)
            .Take(count)
            .Select(c => new
            {
                c.Id,
                c.SubmittedAtUtc,
                c.Prediction!.BurnRateScore,
                c.Prediction.RiskLevel,
                c.Prediction.ModelName,
                c.Prediction.ModelVersion
            })
            .ToListAsync(cancellationToken);

        return items
            .Select(x => new DashboardPredictionSummaryDto(
                x.Id,
                DateTime.SpecifyKind(x.SubmittedAtUtc, DateTimeKind.Utc),
                x.BurnRateScore,
                x.RiskLevel.ToString(),
                x.ModelName,
                x.ModelVersion))
            .ToList();
    }

    public Task<bool> ExistsForUserOnDateAsync(
        string userId,
        DateOnly submissionDateLocal,
        DateTime dayStartUtc,
        DateTime dayEndUtc,
        CancellationToken cancellationToken = default)
    {
        return DbSet
            .AsNoTracking()
            .AnyAsync(
                c => c.UserId == userId &&
                     (c.SubmissionDateLocal == submissionDateLocal ||
                      (c.SubmissionDateLocal == null &&
                       c.SubmittedAtUtc >= dayStartUtc &&
                       c.SubmittedAtUtc < dayEndUtc)),
                cancellationToken);
    }
}
