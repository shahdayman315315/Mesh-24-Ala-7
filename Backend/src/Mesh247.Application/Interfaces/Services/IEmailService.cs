namespace Mesh247.Application.Interfaces.Services;

public interface IEmailService
{
    Task SendPasswordResetOtpEmailAsync(
        string toEmail,
        string otpCode,
        int expiryMinutes,
        CancellationToken cancellationToken = default);
}
