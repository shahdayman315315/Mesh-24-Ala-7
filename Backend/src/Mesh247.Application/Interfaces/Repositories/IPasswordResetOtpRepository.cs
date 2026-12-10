using Mesh247.Domain.Entities;

namespace Mesh247.Application.Interfaces.Repositories;

public interface IPasswordResetOtpRepository : IRepository<PasswordResetOtp>
{
    Task<DateTime?> GetLatestCreatedAtUtcByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task InvalidateActiveOtpsByUserIdAsync(
        string userId,
        DateTime invalidatedAtUtc,
        CancellationToken cancellationToken = default);

    Task<PasswordResetOtp?> GetLatestActiveByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task IncrementFailedAttemptAsync(
        Guid otpId,
        DateTime nowUtc,
        CancellationToken cancellationToken = default);

    Task<bool> TryConsumeAsync(
        Guid otpId,
        string userId,
        string expectedOtpHash,
        DateTime nowUtc,
        CancellationToken cancellationToken = default);
}
