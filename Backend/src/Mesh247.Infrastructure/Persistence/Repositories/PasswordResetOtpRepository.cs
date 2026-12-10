using Mesh247.Application.Interfaces.Repositories;
using Mesh247.Domain.Entities;
using Mesh247.Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Mesh247.Infrastructure.Persistence.Repositories;

public class PasswordResetOtpRepository : Repository<PasswordResetOtp>, IPasswordResetOtpRepository
{
    public PasswordResetOtpRepository(ApplicationDbContext dbContext)
        : base(dbContext)
    {
    }

    public async Task<DateTime?> GetLatestCreatedAtUtcByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var created = await DbSet
            .AsNoTracking()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ThenByDescending(o => o.Id)
            .Select(o => (DateTime?)o.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        return created.HasValue ? DateTime.SpecifyKind(created.Value, DateTimeKind.Utc) : null;
    }

    public async Task InvalidateActiveOtpsByUserIdAsync(
        string userId,
        DateTime invalidatedAtUtc,
        CancellationToken cancellationToken = default)
    {
        await DbSet
            .Where(o =>
                o.UserId == userId &&
                o.ConsumedAtUtc == null &&
                o.InvalidatedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(o => o.InvalidatedAtUtc, invalidatedAtUtc),
                cancellationToken);
    }

    public async Task<PasswordResetOtp?> GetLatestActiveByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(o =>
                o.UserId == userId &&
                o.ConsumedAtUtc == null &&
                o.InvalidatedAtUtc == null)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ThenByDescending(o => o.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task IncrementFailedAttemptAsync(
        Guid otpId,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        await DbSet
            .Where(o =>
                o.Id == otpId &&
                o.ConsumedAtUtc == null &&
                o.InvalidatedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(o => o.AttemptCount, o => o.AttemptCount + 1)
                    .SetProperty(
                        o => o.InvalidatedAtUtc,
                        o => o.AttemptCount + 1 >= o.MaxAttempts ? (DateTime?)nowUtc : null),
                cancellationToken);
    }

    public async Task<bool> TryConsumeAsync(
        Guid otpId,
        string userId,
        string expectedOtpHash,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var rowsAffected = await DbSet
            .Where(o =>
                o.Id == otpId &&
                o.UserId == userId &&
                o.OtpHash == expectedOtpHash &&
                o.ConsumedAtUtc == null &&
                o.InvalidatedAtUtc == null &&
                o.ExpiresAtUtc > nowUtc &&
                o.AttemptCount < o.MaxAttempts)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(o => o.ConsumedAtUtc, nowUtc),
                cancellationToken);

        return rowsAffected == 1;
    }
}
