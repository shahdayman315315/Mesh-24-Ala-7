using System.ComponentModel.DataAnnotations;

namespace Mesh247.Application.Common.Options;

public sealed class PasswordResetOtpOptions
{
    public const string SectionName = "PasswordResetOtp";

    [Range(1, 60)]
    public int ExpiryMinutes { get; set; } = 5;

    [Range(1, 20)]
    public int MaxVerificationAttempts { get; set; } = 5;

    [Range(0, 600)]
    public int ResendCooldownSeconds { get; set; } = 60;

    /// <summary>
    /// Optional dedicated HMAC key for hashing OTPs. When omitted, a domain-separated
    /// subkey is derived from JwtSettings:SecretKey.
    /// </summary>
    public string HmacSecretKey { get; set; } = string.Empty;
}
