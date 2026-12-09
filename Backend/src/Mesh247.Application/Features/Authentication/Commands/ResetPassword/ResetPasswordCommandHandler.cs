using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Auth;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;

namespace Mesh247.Application.Features.Authentication.Commands.ResetPassword;

public sealed class ResetPasswordCommandHandler
    : IRequestHandler<ResetPasswordCommand, Result<MessageResponseDto>>
{
    private readonly IIdentityAuthService _identityAuthService;
    private readonly IUnitOfWork _unitOfWork;

    public ResetPasswordCommandHandler(
        IIdentityAuthService identityAuthService,
        IUnitOfWork unitOfWork)
    {
        _identityAuthService = identityAuthService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<MessageResponseDto>> Handle(
        ResetPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _identityAuthService.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is null)
        {
            return Result<MessageResponseDto>.Failure(
                "Password reset failed",
                "The password reset token is invalid or has expired.",
                400);
        }

        var resetResult = await _identityAuthService.ResetPasswordAsync(
            user,
            request.Token.Trim(),
            request.NewPassword,
            cancellationToken);

        if (!resetResult.Succeeded)
        {
            if (resetResult.Errors.Count > 0)
            {
                return Result<MessageResponseDto>.ValidationFailure(resetResult.Errors);
            }

            return Result<MessageResponseDto>.Failure(
                "Password reset failed",
                "The password reset token is invalid or has expired.",
                400);
        }

        // Revoke any active refresh tokens after a password change.
        await _unitOfWork.RefreshTokens.RevokeActiveTokensByUserIdAsync(
            user.Id,
            DateTime.UtcNow,
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MessageResponseDto>.Success(
            new MessageResponseDto("Your password has been reset successfully."),
            200);
    }
}
