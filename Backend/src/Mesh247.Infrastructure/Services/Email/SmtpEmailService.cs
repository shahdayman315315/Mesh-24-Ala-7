using System.Net;
using System.Net.Mail;
using Mesh247.Application.Common.Options;
using Mesh247.Application.Interfaces.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Mesh247.Infrastructure.Services.Email;

public sealed class SmtpEmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(
        IOptions<EmailSettings> settings,
        IHostEnvironment environment,
        ILogger<SmtpEmailService> logger)
    {
        _settings = settings.Value;
        _environment = environment;
        _logger = logger;
    }

    public async Task SendPasswordResetOtpEmailAsync(
        string toEmail,
        string otpCode,
        int expiryMinutes,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toEmail);
        ArgumentException.ThrowIfNullOrWhiteSpace(otpCode);

        var subject = "Mesh 24/7 — Password Reset Verification Code";
        var body =
            "A password reset was requested for your Mesh 24/7 account.\n\n" +
            $"Your 6-digit verification code is: {otpCode}\n\n" +
            $"This code will expire in {expiryMinutes} minutes.\n\n" +
            "If you did not request this, you can safely ignore this email.";

        var hasSmtpHost = !string.IsNullOrWhiteSpace(_settings.Host) &&
                          !string.IsNullOrWhiteSpace(_settings.SenderEmail);

        if (!hasSmtpHost)
        {
            if (!_environment.IsDevelopment())
            {
                throw new InvalidOperationException("SMTP email settings are not configured.");
            }

            await WriteDevelopmentPickupEmailAsync(toEmail, subject, body, cancellationToken);
            return;
        }

        using var message = new MailMessage
        {
            From = new MailAddress(_settings.SenderEmail, _settings.SenderDisplayName),
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };
        message.To.Add(toEmail);

        using var smtpClient = new SmtpClient(_settings.Host, _settings.Port)
        {
            EnableSsl = _settings.EnableSsl
        };

        if (!string.IsNullOrWhiteSpace(_settings.Username))
        {
            smtpClient.Credentials = new NetworkCredential(_settings.Username, _settings.Password);
        }

        await smtpClient.SendMailAsync(message, cancellationToken);
    }

    private async Task WriteDevelopmentPickupEmailAsync(
        string toEmail,
        string subject,
        string body,
        CancellationToken cancellationToken)
    {
        var pickupDirectory = Path.Combine(Path.GetTempPath(), "mesh247-dev-emails");
        Directory.CreateDirectory(pickupDirectory);

        var fileName = $"password-reset-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.txt";
        var filePath = Path.Combine(pickupDirectory, fileName);

        var content =
            $"To: {toEmail}\n" +
            $"Subject: {subject}\n" +
            $"CreatedAtUtc: {DateTime.UtcNow:O}\n\n" +
            $"{body}\n";

        await File.WriteAllTextAsync(filePath, content, cancellationToken);

        _logger.LogInformation(
            "SMTP host is not configured in Development; wrote password reset email pickup file to {PickupDirectory}.",
            pickupDirectory);
    }
}
