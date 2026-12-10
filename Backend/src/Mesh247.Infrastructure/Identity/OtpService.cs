using System.Security.Cryptography;
using System.Text;
using Mesh247.Application.Common.Options;
using Mesh247.Application.Interfaces.Services;
using Microsoft.Extensions.Options;

namespace Mesh247.Infrastructure.Identity;

public sealed class OtpService : IOtpService
{
    private const string SubkeyPurpose = "Mesh247:PasswordResetOtp:HMAC-SHA256:v1";
    private readonly byte[] _hmacKey;

    public OtpService(
        IOptions<PasswordResetOtpOptions> otpOptions,
        IOptions<JwtSettings> jwtOptions)
    {
        ArgumentNullException.ThrowIfNull(otpOptions);
        ArgumentNullException.ThrowIfNull(jwtOptions);

        var configuredKey = otpOptions.Value?.HmacSecretKey;
        if (!string.IsNullOrWhiteSpace(configuredKey))
        {
            _hmacKey = Encoding.UTF8.GetBytes(configuredKey);
        }
        else
        {
            var jwtSecret = jwtOptions.Value?.SecretKey;
            if (string.IsNullOrWhiteSpace(jwtSecret))
            {
                throw new InvalidOperationException(
                    "Unable to initialize OTP HMAC key: configure PasswordResetOtp:HmacSecretKey or JwtSettings:SecretKey.");
            }

            // Derive a domain-separated subkey from JwtSettings:SecretKey so existing deployments
            // do not fail startup while keeping OTP HMACs cryptographically independent from JWT signing.
            _hmacKey = HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(jwtSecret),
                Encoding.UTF8.GetBytes(SubkeyPurpose));
        }
    }

    public string GenerateSixDigitOtp()
    {
        var value = RandomNumberGenerator.GetInt32(0, 1_000_000);
        return value.ToString("D6");
    }

    public string GenerateSalt()
    {
        var bytes = RandomNumberGenerator.GetBytes(16);
        return Convert.ToHexString(bytes);
    }

    public string ComputeOtpHash(string userId, string salt, string otp)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(salt);
        ArgumentException.ThrowIfNullOrWhiteSpace(otp);

        var payload = Encoding.UTF8.GetBytes($"{userId}:{salt}:{otp}");
        var hash = HMACSHA256.HashData(_hmacKey, payload);
        return Convert.ToHexString(hash);
    }

    public bool VerifyOtpHash(string userId, string salt, string otp, string expectedHash)
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(salt) ||
            string.IsNullOrWhiteSpace(otp) ||
            string.IsNullOrWhiteSpace(expectedHash))
        {
            return false;
        }

        byte[] expectedBytes;
        try
        {
            expectedBytes = Convert.FromHexString(expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }

        var payload = Encoding.UTF8.GetBytes($"{userId}:{salt}:{otp}");
        var computedBytes = HMACSHA256.HashData(_hmacKey, payload);

        return expectedBytes.Length == computedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(computedBytes, expectedBytes);
    }
}
