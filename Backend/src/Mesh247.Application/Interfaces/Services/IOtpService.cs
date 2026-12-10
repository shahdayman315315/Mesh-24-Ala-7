namespace Mesh247.Application.Interfaces.Services;

public interface IOtpService
{
    string GenerateSixDigitOtp();

    string GenerateSalt();

    string ComputeOtpHash(string userId, string salt, string otp);

    bool VerifyOtpHash(string userId, string salt, string otp, string expectedHash);
}
