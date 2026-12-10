using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Common.Options;
using Mesh247.Application.Dtos.Auth;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;
using Mesh247.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Mesh247.Application.Features.Authentication.Commands.ForgotPassword;

public sealed class ForgotPasswordCommandHandler
    : IRequestHandler<ForgotPasswordCommand, Result<MessageResponseDto>>
{
    private const string GenericResponseMessage =
        "If an account with that email address exists, a 6-digit verification code has been sent.";

    private readonly IIdentityAuthService _identityAuthService;
    private readonly IEmailService _emailService;
    private readonly IOtpService _otpService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly PasswordResetOtpOptions _otpOptions;

    public ForgotPasswordCommandHandler(
        IIdentityAuthService identityAuthService,
        IEmailService emailService,
        IOtpService otpService,
        IUnitOfWork unitOfWork,
        IOptions<PasswordResetOtpOptions> otpOptions)
    {
        _identityAuthService = identityAuthService;
        _emailService = emailService;
        _otpService = otpService;
        _unitOfWork = unitOfWork;
        _otpOptions = otpOptions.Value;
    }

    public async Task<Result<MessageResponseDto>> Handle(
        ForgotPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim();
        var user = await _identityAuthService.FindByEmailAsync(normalizedEmail, cancellationToken);

        if (user is not null && !string.IsNullOrWhiteSpace(user.Email))
        {
            var nowUtc = DateTime.UtcNow;

            // Enforce per-account resend cooldown without revealing whether the account exists.
            if (_otpOptions.ResendCooldownSeconds > 0)
            {
                var latestCreatedAtUtc = await _unitOfWork.PasswordResetOtps
                    .GetLatestCreatedAtUtcByUserIdAsync(user.Id, cancellationToken);

                if (latestCreatedAtUtc.HasValue &&
                    (nowUtc - latestCreatedAtUtc.Value).TotalSeconds < _otpOptions.ResendCooldownSeconds)
                {
                    return Result<MessageResponseDto>.Success(
                        new MessageResponseDto(GenericResponseMessage),
                        200);
                }
            }

            var otpCode = _otpService.GenerateSixDigitOtp();
            var salt = _otpService.GenerateSalt();
            var otpHash = _otpService.ComputeOtpHash(user.Id, salt, otpCode);

            var otpEntity = new PasswordResetOtp
            {
                UserId = user.Id,
                OtpHash = otpHash,
                OtpSalt = salt,
                ExpiresAtUtc = nowUtc.AddMinutes(_otpOptions.ExpiryMinutes),
                AttemptCount = 0,
                MaxAttempts = _otpOptions.MaxVerificationAttempts,
                CreatedAtUtc = nowUtc
            };

            // Atomically invalidate any previous active OTPs and persist the new hashed OTP.
            await _unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                await _unitOfWork.PasswordResetOtps.InvalidateActiveOtpsByUserIdAsync(user.Id, nowUtc, ct);
                await _unitOfWork.PasswordResetOtps.AddAsync(otpEntity, ct);
                await _unitOfWork.SaveChangesAsync(ct);
            }, cancellationToken);

            // Send OTP email outside the database transaction.
            await _emailService.SendPasswordResetOtpEmailAsync(
                user.Email,
                otpCode,
                _otpOptions.ExpiryMinutes,
                cancellationToken);
        }

        return Result<MessageResponseDto>.Success(
            new MessageResponseDto(GenericResponseMessage),
            200);
    }
}
