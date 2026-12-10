using Mesh247.Domain.Common;

namespace Mesh247.Domain.Entities;

public class PasswordResetOtp : BaseEntity
{
    public string UserId { get; set; } = string.Empty;

    public string OtpHash { get; set; } = string.Empty;

    public string OtpSalt { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public int AttemptCount { get; set; }

    public int MaxAttempts { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? ConsumedAtUtc { get; set; }

    public DateTime? InvalidatedAtUtc { get; set; }

    public ApplicationUser User { get; set; } = null!;
}
