using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Auth;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;

namespace Mesh247.Application.Features.Authentication.Commands.ResetPassword;

public sealed class ResetPasswordCommandHandler
    : IRequestHandler<ResetPasswordCommand, Result<MessageResponseDto>>
{
    private const string FailedTitle = "Password reset failed";
    private const string InvalidOtpDetail = "The verification code is invalid or has expired.";

    private readonly IIdentityAuthService _identityAuthService;
    private readonly IOtpService _otpService;
    private readonly IUnitOfWork _unitOfWork;

    public ResetPasswordCommandHandler(
        IIdentityAuthService identityAuthService,
        IOtpService otpService,
        IUnitOfWork unitOfWork)
    {
        _identityAuthService = identityAuthService;
        _otpService = otpService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<MessageResponseDto>> Handle(
        ResetPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _identityAuthService.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is null)
        {
            return Result<MessageResponseDto>.Failure(FailedTitle, InvalidOtpDetail, 400);
        }

        var activeOtp = await _unitOfWork.PasswordResetOtps.GetLatestActiveByUserIdAsync(
            user.Id,
            cancellationToken);

        var nowUtc = DateTime.UtcNow;

        if (activeOtp is null ||
            activeOtp.ExpiresAtUtc <= nowUtc ||
            activeOtp.AttemptCount >= activeOtp.MaxAttempts)
        {
            return Result<MessageResponseDto>.Failure(FailedTitle, InvalidOtpDetail, 400);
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

            return Result<MessageResponseDto>.Failure(FailedTitle, InvalidOtpDetail, 400);
        }

        bool consumed = false;
        IdentityPasswordResetResult? resetResult = null;

        try
        {
            // Execute atomic OTP consumption + Identity password reset + refresh-token revocation
            // in a single database transaction so concurrent requests cannot reuse the same OTP
            // and weak-password validation failures roll back cleanly.
            await _unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                consumed = await _unitOfWork.PasswordResetOtps.TryConsumeAsync(
                    activeOtp.Id,
                    user.Id,
                    activeOtp.OtpHash,
                    nowUtc,
                    ct);

                if (!consumed)
                {
                    return;
                }

                resetResult = await _identityAuthService.ResetPasswordForVerifiedUserAsync(
                    user,
                    request.NewPassword,
                    ct);

                if (!resetResult.Succeeded)
                {
                    throw new PasswordResetPolicyException(resetResult);
                }

                await _unitOfWork.RefreshTokens.RevokeActiveTokensByUserIdAsync(
                    user.Id,
                    nowUtc,
                    ct);
                await _unitOfWork.SaveChangesAsync(ct);
            }, cancellationToken);
        }
        catch (PasswordResetPolicyException ex)
        {
            if (ex.ResetResult.Errors.Count > 0)
            {
                return Result<MessageResponseDto>.ValidationFailure(ex.ResetResult.Errors);
            }

            return Result<MessageResponseDto>.Failure(FailedTitle, InvalidOtpDetail, 400);
        }

        if (!consumed || resetResult is null || !resetResult.Succeeded)
        {
            return Result<MessageResponseDto>.Failure(FailedTitle, InvalidOtpDetail, 400);
        }

        return Result<MessageResponseDto>.Success(
            new MessageResponseDto("Your password has been reset successfully."),
            200);
    }

    private sealed class PasswordResetPolicyException : Exception
    {
        public IdentityPasswordResetResult ResetResult { get; }

        public PasswordResetPolicyException(IdentityPasswordResetResult resetResult)
        {
            ResetResult = resetResult;
        }
    }
}
