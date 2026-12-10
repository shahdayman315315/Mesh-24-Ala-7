using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Auth;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;

namespace Mesh247.Application.Features.Authentication.Commands.VerifyResetOtp;

public sealed class VerifyResetOtpCommandHandler
    : IRequestHandler<VerifyResetOtpCommand, Result<MessageResponseDto>>
{
    private const string InvalidOtpTitle = "OTP verification failed";
    private const string InvalidOtpDetail = "The verification code is invalid or has expired.";

    private readonly IIdentityAuthService _identityAuthService;
    private readonly IOtpService _otpService;
    private readonly IUnitOfWork _unitOfWork;

    public VerifyResetOtpCommandHandler(
        IIdentityAuthService identityAuthService,
        IOtpService otpService,
        IUnitOfWork unitOfWork)
    {
        _identityAuthService = identityAuthService;
        _otpService = otpService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<MessageResponseDto>> Handle(
        VerifyResetOtpCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _identityAuthService.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is null)
        {
            return Result<MessageResponseDto>.Failure(InvalidOtpTitle, InvalidOtpDetail, 400);
        }

        var activeOtp = await _unitOfWork.PasswordResetOtps.GetLatestActiveByUserIdAsync(
            user.Id,
            cancellationToken);

        var nowUtc = DateTime.UtcNow;

        if (activeOtp is null ||
            activeOtp.ExpiresAtUtc <= nowUtc ||
            activeOtp.AttemptCount >= activeOtp.MaxAttempts)
        {
            return Result<MessageResponseDto>.Failure(InvalidOtpTitle, InvalidOtpDetail, 400);
        }

        var isValid = _otpService.VerifyOtpHash(
            user.Id,
            activeOtp.OtpSalt,
            request.Otp.Trim(),
            activeOtp.OtpHash);

        if (!isValid)
        {
            await _unitOfWork.PasswordResetOtps.IncrementFailedAttemptAsync(
                activeOtp.Id,
                nowUtc,
                cancellationToken);

            return Result<MessageResponseDto>.Failure(InvalidOtpTitle, InvalidOtpDetail, 400);
        }

        // Do NOT consume the OTP here; it will be atomically consumed when ResetPassword executes.
        return Result<MessageResponseDto>.Success(
            new MessageResponseDto("Verification code is valid."),
            200);
    }
}
