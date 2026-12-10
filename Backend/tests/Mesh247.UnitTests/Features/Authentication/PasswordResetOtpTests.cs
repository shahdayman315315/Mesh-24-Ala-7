using System.Collections.Concurrent;
using Mesh247.Application.Common.Options;
using Mesh247.Application.Features.Authentication.Commands.ForgotPassword;
using Mesh247.Application.Features.Authentication.Commands.Login;
using Mesh247.Application.Features.Authentication.Commands.RefreshToken;
using Mesh247.Application.Features.Authentication.Commands.ResetPassword;
using Mesh247.Application.Features.Authentication.Commands.VerifyResetOtp;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;
using Mesh247.Domain.Entities;
using Mesh247.Infrastructure;
using Mesh247.Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Mesh247.UnitTests.Features.Authentication;

public sealed class PasswordResetOtpTests
{
    private const string LocalDbConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=Mesh247Db;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True;";

    private static ServiceProvider BuildServiceProvider(
        CapturingEmailService emailService,
        int expiryMinutes = 5,
        int maxAttempts = 5,
        int resendCooldownSeconds = 60)
    {
        var configValues = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = LocalDbConnectionString,
            ["JwtSettings:SecretKey"] = "TestOnlySecretKeyForOtpResetVerification123456789012",
            ["JwtSettings:Issuer"] = "Mesh247.Test",
            ["JwtSettings:Audience"] = "Mesh247.Test",
            ["JwtSettings:DurationInMinutes"] = "60",
            ["JwtSettings:RefreshTokenDurationInDays"] = "7",
            ["MlService:BaseUrl"] = "http://localhost:8000",
            ["MlService:ApiKey"] = "",
            ["MlService:TimeoutSeconds"] = "30",
            ["RiskClassification:LowMaximum"] = "0.33",
            ["RiskClassification:ModerateMaximum"] = "0.66",
            ["CheckInRetry:MaxAttempts"] = "3",
            ["PasswordResetOtp:ExpiryMinutes"] = expiryMinutes.ToString(),
            ["PasswordResetOtp:MaxVerificationAttempts"] = maxAttempts.ToString(),
            ["PasswordResetOtp:ResendCooldownSeconds"] = resendCooldownSeconds.ToString()
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructureServices(configuration);

        var existingEmail = services.FirstOrDefault(d => d.ServiceType == typeof(IEmailService));
        if (existingEmail is not null)
        {
            services.Remove(existingEmail);
        }

        services.AddSingleton<IEmailService>(emailService);
        return services.BuildServiceProvider();
    }

    private static async Task<(string UserId, string Email)> CreateUserWithPasswordAsync(
        IServiceProvider sp,
        string password)
    {
        using var scope = sp.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityAuthService>();

        var email = $"otp-{Guid.NewGuid():N}@example.com";
        var user = new ApplicationUser
        {
            FullName = "OTP Test User",
            Email = email,
            UserName = email
        };

        var created = await identity.CreateUserAsync(user, password);
        Assert.True(created.Succeeded);
        return (user.Id, email);
    }

    private static async Task CleanupUserAsync(IServiceProvider sp, string userId)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await db.PasswordResetOtps.Where(o => o.UserId == userId).ExecuteDeleteAsync();
        await db.RefreshTokens.Where(r => r.UserId == userId).ExecuteDeleteAsync();
        await db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task EndToEnd_OtpGeneration_VerifyWithoutConsuming_ResetPassword_AndReusePrevention()
    {
        var emailCapture = new CapturingEmailService();
        await using var sp = BuildServiceProvider(emailCapture);
        const string oldPassword = "OldPassword123!";
        const string newPassword = "NewPassword456!";
        var (userId, email) = await CreateUserWithPasswordAsync(sp, oldPassword);

        try
        {
            // 1. Login with old password + obtain active refresh token (verifies login/refresh work unaffected)
            string activeRefreshToken;
            using (var scope = sp.CreateScope())
            {
                var loginHandler = new LoginCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<ITokenService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());

                var loginResult = await loginHandler.Handle(new LoginCommand(email, oldPassword), CancellationToken.None);
                Assert.True(loginResult.IsSuccess);
                activeRefreshToken = loginResult.Data!.RefreshToken;

                var refreshHandler = new RefreshTokenCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<ITokenService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());

                var refreshResult = await refreshHandler.Handle(new RefreshTokenCommand(activeRefreshToken), CancellationToken.None);
                Assert.True(refreshResult.IsSuccess);
                activeRefreshToken = refreshResult.Data!.RefreshToken;
            }

            // 2. Request OTP
            using (var scope = sp.CreateScope())
            {
                var forgotHandler = new ForgotPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IEmailService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                    scope.ServiceProvider.GetRequiredService<IOptions<PasswordResetOtpOptions>>());

                var forgotResult = await forgotHandler.Handle(new ForgotPasswordCommand(email), CancellationToken.None);
                Assert.True(forgotResult.IsSuccess);
                Assert.Equal(200, forgotResult.StatusCode);
            }

            var sent = Assert.Single(emailCapture.SentEmails);
            Assert.Equal(email, sent.ToEmail);
            Assert.Equal(5, sent.ExpiryMinutes);
            Assert.Matches(@"^\d{6}$", sent.OtpCode);

            // Verify OTP is NOT stored in plaintext in SQL Server
            using (var scope = sp.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var otpRow = await db.PasswordResetOtps.AsNoTracking().SingleAsync(o => o.UserId == userId);
                Assert.NotEqual(sent.OtpCode, otpRow.OtpHash);
                Assert.Equal(64, otpRow.OtpHash.Length);
                Assert.DoesNotContain(sent.OtpCode, otpRow.OtpHash);
                Assert.Null(otpRow.ConsumedAtUtc);
            }

            // 3. Verify OTP -> succeeds and does NOT consume OTP
            using (var scope = sp.CreateScope())
            {
                var verifyHandler = new VerifyResetOtpCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());

                var verifyResult = await verifyHandler.Handle(
                    new VerifyResetOtpCommand(email, sent.OtpCode),
                    CancellationToken.None);

                Assert.True(verifyResult.IsSuccess);
                Assert.Equal(200, verifyResult.StatusCode);

                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var otpRow = await db.PasswordResetOtps.AsNoTracking().SingleAsync(o => o.UserId == userId);
                Assert.Null(otpRow.ConsumedAtUtc);
            }

            // 4. Reset Password with valid OTP -> succeeds and atomically consumes OTP
            using (var scope = sp.CreateScope())
            {
                var resetHandler = new ResetPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());

                var resetResult = await resetHandler.Handle(
                    new ResetPasswordCommand(email, sent.OtpCode, newPassword, newPassword),
                    CancellationToken.None);

                Assert.True(resetResult.IsSuccess);
                Assert.Equal(200, resetResult.StatusCode);

                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var otpRow = await db.PasswordResetOtps.AsNoTracking().SingleAsync(o => o.UserId == userId);
                Assert.NotNull(otpRow.ConsumedAtUtc);
            }

            // 5. Reuse prevention: same OTP cannot be verified or used to reset again
            using (var scope = sp.CreateScope())
            {
                var verifyHandler = new VerifyResetOtpCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
                var reuseVerify = await verifyHandler.Handle(
                    new VerifyResetOtpCommand(email, sent.OtpCode),
                    CancellationToken.None);
                Assert.False(reuseVerify.IsSuccess);
                Assert.Equal(400, reuseVerify.StatusCode);

                var resetHandler = new ResetPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
                var reuseReset = await resetHandler.Handle(
                    new ResetPasswordCommand(email, sent.OtpCode, "AnotherPass789!", "AnotherPass789!"),
                    CancellationToken.None);
                Assert.False(reuseReset.IsSuccess);
                Assert.Equal(400, reuseReset.StatusCode);
            }

            // 6. Old password fails login, new password succeeds login, and old refresh token is revoked
            using (var scope = sp.CreateScope())
            {
                var loginHandler = new LoginCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<ITokenService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());

                var oldLogin = await loginHandler.Handle(new LoginCommand(email, oldPassword), CancellationToken.None);
                Assert.False(oldLogin.IsSuccess);
                Assert.Equal(401, oldLogin.StatusCode);

                var newLogin = await loginHandler.Handle(new LoginCommand(email, newPassword), CancellationToken.None);
                Assert.True(newLogin.IsSuccess);
                Assert.Equal(200, newLogin.StatusCode);

                var refreshHandler = new RefreshTokenCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<ITokenService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
                var oldRefresh = await refreshHandler.Handle(new RefreshTokenCommand(activeRefreshToken), CancellationToken.None);
                Assert.False(oldRefresh.IsSuccess);
                Assert.Equal(401, oldRefresh.StatusCode);
            }
        }
        finally
        {
            await CleanupUserAsync(sp, userId);
        }
    }

    [Fact]
    public async Task IncorrectOtp_MaxVerificationAttempts_AndExpiredOtp_AreRejected()
    {
        var emailCapture = new CapturingEmailService();
        await using var sp = BuildServiceProvider(emailCapture, maxAttempts: 5, resendCooldownSeconds: 0);
        var (userId, email) = await CreateUserWithPasswordAsync(sp, "StartPass123!");

        try
        {
            using (var scope = sp.CreateScope())
            {
                var forgotHandler = new ForgotPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IEmailService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                    scope.ServiceProvider.GetRequiredService<IOptions<PasswordResetOtpOptions>>());
                await forgotHandler.Handle(new ForgotPasswordCommand(email), CancellationToken.None);
            }

            var validOtp = emailCapture.SentEmails.Single().OtpCode;
            var wrongOtp = validOtp == "000000" ? "999999" : "000000";

            // 5 incorrect attempts exhaust the OTP
            for (var i = 0; i < 5; i++)
            {
                using var scope = sp.CreateScope();
                var verifyHandler = new VerifyResetOtpCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());

                var bad = await verifyHandler.Handle(new VerifyResetOtpCommand(email, wrongOtp), CancellationToken.None);
                Assert.False(bad.IsSuccess);
                Assert.Equal(400, bad.StatusCode);
            }

            // Even the valid OTP is now rejected because max attempts (5) was reached
            using (var scope = sp.CreateScope())
            {
                var verifyHandler = new VerifyResetOtpCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());

                var blocked = await verifyHandler.Handle(new VerifyResetOtpCommand(email, validOtp), CancellationToken.None);
                Assert.False(blocked.IsSuccess);
                Assert.Equal(400, blocked.StatusCode);

                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var otpRow = await db.PasswordResetOtps.AsNoTracking().SingleAsync(o => o.UserId == userId);
                Assert.Equal(5, otpRow.AttemptCount);
                Assert.NotNull(otpRow.InvalidatedAtUtc);
            }

            // Issue a new OTP and force its ExpiresAtUtc into the past -> rejected by both Verify and Reset
            using (var scope = sp.CreateScope())
            {
                var forgotHandler = new ForgotPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IEmailService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                    scope.ServiceProvider.GetRequiredService<IOptions<PasswordResetOtpOptions>>());
                await forgotHandler.Handle(new ForgotPasswordCommand(email), CancellationToken.None);

                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var latest = await db.PasswordResetOtps
                    .Where(o => o.UserId == userId && o.InvalidatedAtUtc == null)
                    .SingleAsync();
                latest.ExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1);
                await db.SaveChangesAsync();
            }

            var expiredOtp = emailCapture.SentEmails.Last().OtpCode;

            using (var scope = sp.CreateScope())
            {
                var verifyHandler = new VerifyResetOtpCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
                var expVerify = await verifyHandler.Handle(new VerifyResetOtpCommand(email, expiredOtp), CancellationToken.None);
                Assert.False(expVerify.IsSuccess);
                Assert.Equal(400, expVerify.StatusCode);

                var resetHandler = new ResetPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
                var expReset = await resetHandler.Handle(
                    new ResetPasswordCommand(email, expiredOtp, "NewPass123!", "NewPass123!"),
                    CancellationToken.None);
                Assert.False(expReset.IsSuccess);
                Assert.Equal(400, expReset.StatusCode);
            }
        }
        finally
        {
            await CleanupUserAsync(sp, userId);
        }
    }

    [Fact]
    public async Task ResendCooldown_PreviousOtpInvalidation_AndUnknownEmailGenericResponse()
    {
        var emailCapture = new CapturingEmailService();
        await using var sp = BuildServiceProvider(emailCapture, resendCooldownSeconds: 60);
        var (userId, email) = await CreateUserWithPasswordAsync(sp, "StartPass123!");

        try
        {
            // Unknown email returns same generic 200 OK and sends no email
            string unknownMessage;
            using (var scope = sp.CreateScope())
            {
                var forgotHandler = new ForgotPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IEmailService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                    scope.ServiceProvider.GetRequiredService<IOptions<PasswordResetOtpOptions>>());

                var unknownResult = await forgotHandler.Handle(
                    new ForgotPasswordCommand($"unknown-{Guid.NewGuid():N}@example.com"),
                    CancellationToken.None);
                Assert.True(unknownResult.IsSuccess);
                Assert.Equal(200, unknownResult.StatusCode);
                unknownMessage = unknownResult.Data!.Message;
                Assert.Empty(emailCapture.SentEmails);
            }

            // First request for existing email -> sends OTP #1 and returns identical generic message
            using (var scope = sp.CreateScope())
            {
                var forgotHandler = new ForgotPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IEmailService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                    scope.ServiceProvider.GetRequiredService<IOptions<PasswordResetOtpOptions>>());

                var first = await forgotHandler.Handle(new ForgotPasswordCommand(email), CancellationToken.None);
                Assert.True(first.IsSuccess);
                Assert.Equal(unknownMessage, first.Data!.Message);

                // Immediate second request within 60s cooldown -> generic 200 OK, NO second email sent
                var withinCooldown = await forgotHandler.Handle(new ForgotPasswordCommand(email), CancellationToken.None);
                Assert.True(withinCooldown.IsSuccess);
                Assert.Equal(unknownMessage, withinCooldown.Data!.Message);
                Assert.Single(emailCapture.SentEmails);
            }

            var otp1 = emailCapture.SentEmails.Single().OtpCode;

            // Backdate OTP #1 CreatedAtUtc past 60s cooldown and request resend -> invalidates OTP #1 and issues OTP #2
            using (var scope = sp.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var row1 = await db.PasswordResetOtps.SingleAsync(o => o.UserId == userId);
                row1.CreatedAtUtc = DateTime.UtcNow.AddSeconds(-65);
                await db.SaveChangesAsync();

                var forgotHandler = new ForgotPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IEmailService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                    scope.ServiceProvider.GetRequiredService<IOptions<PasswordResetOtpOptions>>());

                await forgotHandler.Handle(new ForgotPasswordCommand(email), CancellationToken.None);
            }

            Assert.Equal(2, emailCapture.SentEmails.Count);
            var otp2 = emailCapture.SentEmails.Last().OtpCode;

            // OTP #1 is invalidated; OTP #2 is valid
            using (var scope = sp.CreateScope())
            {
                var verifyHandler = new VerifyResetOtpCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());

                if (otp1 != otp2)
                {
                    var oldCheck = await verifyHandler.Handle(new VerifyResetOtpCommand(email, otp1), CancellationToken.None);
                    Assert.False(oldCheck.IsSuccess);
                }

                var newCheck = await verifyHandler.Handle(new VerifyResetOtpCommand(email, otp2), CancellationToken.None);
                Assert.True(newCheck.IsSuccess);
            }
        }
        finally
        {
            await CleanupUserAsync(sp, userId);
        }
    }

    [Fact]
    public async Task ResetPassword_WithIncorrectOtpOrWeakPassword_RejectsSafely_AndValidatorBlocksNonOtpTokens()
    {
        var validator = new ResetPasswordCommandValidator();
        var oldLinkTokenValidation = validator.Validate(new ResetPasswordCommand(
            "user@example.com",
            "CfDJ8SomeLegacyBase64UrlResetLinkToken",
            "StrongPass123!",
            "StrongPass123!"));
        Assert.False(oldLinkTokenValidation.IsValid);

        var emailCapture = new CapturingEmailService();
        await using var sp = BuildServiceProvider(emailCapture);
        var (userId, email) = await CreateUserWithPasswordAsync(sp, "StartPass123!");

        try
        {
            using (var scope = sp.CreateScope())
            {
                var forgotHandler = new ForgotPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IEmailService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                    scope.ServiceProvider.GetRequiredService<IOptions<PasswordResetOtpOptions>>());
                await forgotHandler.Handle(new ForgotPasswordCommand(email), CancellationToken.None);
            }

            var validOtp = emailCapture.SentEmails.Single().OtpCode;
            var wrongOtp = validOtp == "111111" ? "222222" : "111111";

            // Incorrect OTP during reset -> 400 and increments AttemptCount
            using (var scope = sp.CreateScope())
            {
                var resetHandler = new ResetPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());

                var wrongResult = await resetHandler.Handle(
                    new ResetPasswordCommand(email, wrongOtp, "StrongPass456!", "StrongPass456!"),
                    CancellationToken.None);
                Assert.False(wrongResult.IsSuccess);
                Assert.Equal(400, wrongResult.StatusCode);
            }

            // Weak new password -> 400 ValidationFailure and transaction rolls back (OTP stays unconsumed!)
            using (var scope = sp.CreateScope())
            {
                var resetHandler = new ResetPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());

                var weakResult = await resetHandler.Handle(
                    new ResetPasswordCommand(email, validOtp, "123", "123"),
                    CancellationToken.None);
                Assert.False(weakResult.IsSuccess);
                Assert.Equal(400, weakResult.StatusCode);
                Assert.NotNull(weakResult.ValidationErrors);
                Assert.True(weakResult.ValidationErrors!.ContainsKey("NewPassword"));

                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var otpRow = await db.PasswordResetOtps.AsNoTracking().SingleAsync(o => o.UserId == userId);
                Assert.Null(otpRow.ConsumedAtUtc);
            }
        }
        finally
        {
            await CleanupUserAsync(sp, userId);
        }
    }

    [Fact]
    public async Task SqlServer_ConcurrentResetPasswordRequests_OnlyOneConsumesOtpAndSucceeds()
    {
        var emailCapture = new CapturingEmailService();
        await using var sp = BuildServiceProvider(emailCapture);
        var (userId, email) = await CreateUserWithPasswordAsync(sp, "StartPass123!");

        try
        {
            using (var scope = sp.CreateScope())
            {
                var forgotHandler = new ForgotPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IEmailService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                    scope.ServiceProvider.GetRequiredService<IOptions<PasswordResetOtpOptions>>());
                await forgotHandler.Handle(new ForgotPasswordCommand(email), CancellationToken.None);
            }

            var validOtp = emailCapture.SentEmails.Single().OtpCode;
            var startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            async Task<Mesh247.Application.Common.Models.Result<Mesh247.Application.Dtos.Auth.MessageResponseDto>> RunResetAsync(string candidatePassword)
            {
                using var scope = sp.CreateScope();
                var handler = new ResetPasswordCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IIdentityAuthService>(),
                    scope.ServiceProvider.GetRequiredService<IOtpService>(),
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>());

                await startGate.Task;
                return await handler.Handle(
                    new ResetPasswordCommand(email, validOtp, candidatePassword, candidatePassword),
                    CancellationToken.None);
            }

            var t1 = Task.Run(() => RunResetAsync("WinnerPass123!"));
            var t2 = Task.Run(() => RunResetAsync("LoserPass456!"));
            startGate.SetResult();

            var results = await Task.WhenAll(t1, t2);

            Assert.Single(results, r => r.IsSuccess && r.StatusCode == 200);
            Assert.Single(results, r => !r.IsSuccess && r.StatusCode == 400);

            using var verifyScope = sp.CreateScope();
            var db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var otpRow = await db.PasswordResetOtps.AsNoTracking().SingleAsync(o => o.UserId == userId);
            Assert.NotNull(otpRow.ConsumedAtUtc);
        }
        finally
        {
            await CleanupUserAsync(sp, userId);
        }
    }

    private sealed record SentOtpEmail(string ToEmail, string OtpCode, int ExpiryMinutes);

    private sealed class CapturingEmailService : IEmailService
    {
        public ConcurrentQueue<SentOtpEmail> SentEmails { get; } = new();

        public Task SendPasswordResetOtpEmailAsync(
            string toEmail,
            string otpCode,
            int expiryMinutes,
            CancellationToken cancellationToken = default)
        {
            SentEmails.Enqueue(new SentOtpEmail(toEmail, otpCode, expiryMinutes));
            return Task.CompletedTask;
        }
    }
}
