using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Auth;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;
using DomainRefreshToken = Mesh247.Domain.Entities.RefreshToken;

namespace Mesh247.Application.Features.Authentication.Commands.RefreshToken;

public sealed class RefreshTokenCommandHandler
    : IRequestHandler<RefreshTokenCommand, Result<AuthTokensResponseDto>>
{
    private readonly IIdentityAuthService _identityAuthService;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;

    public RefreshTokenCommandHandler(
        IIdentityAuthService identityAuthService,
        ITokenService tokenService,
        IUnitOfWork unitOfWork)
    {
        _identityAuthService = identityAuthService;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<AuthTokensResponseDto>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        var tokenHash = _tokenService.HashRefreshToken(request.RefreshToken);
        var storedToken = await _unitOfWork.RefreshTokens.GetByTokenHashAsync(
            tokenHash,
            trackChanges: true,
            cancellationToken);

        if (storedToken is null)
        {
            return Result<AuthTokensResponseDto>.Failure(
                "Invalid refresh token",
                "The provided refresh token is invalid.",
                401);
        }

        var utcNow = DateTime.UtcNow;

        if (storedToken.IsRevoked)
        {
            // Reuse of a revoked/already rotated refresh token: revoke all active sessions for this user.
            await _unitOfWork.RefreshTokens.RevokeActiveTokensByUserIdAsync(
                storedToken.UserId,
                utcNow,
                cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<AuthTokensResponseDto>.Failure(
                "Invalid refresh token",
                "The provided refresh token is no longer valid.",
                401);
        }

        if (storedToken.IsExpired)
        {
            return Result<AuthTokensResponseDto>.Failure(
                "Expired refresh token",
                "The provided refresh token has expired.",
                401);
        }

        var user = await _identityAuthService.FindByIdAsync(storedToken.UserId, cancellationToken);
        if (user is null)
        {
            return Result<AuthTokensResponseDto>.Failure(
                "Invalid refresh token",
                "The provided refresh token is invalid.",
                401);
        }

        var accessToken = _tokenService.GenerateAccessToken(user);
        var accessTokenExpiresAtUtc = _tokenService.GetAccessTokenExpirationUtc(utcNow);

        var newRawRefreshToken = _tokenService.GenerateRefreshToken();
        var newRefreshTokenHash = _tokenService.HashRefreshToken(newRawRefreshToken);
        var newRefreshTokenExpiresAtUtc = _tokenService.GetRefreshTokenExpirationUtc(utcNow);

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            storedToken.RevokedAtUtc = utcNow;
            storedToken.ReplacedByTokenHash = newRefreshTokenHash;

            var replacementToken = new DomainRefreshToken
            {
                UserId = user.Id,
                TokenHash = newRefreshTokenHash,
                CreatedAtUtc = utcNow,
                ExpiresAtUtc = newRefreshTokenExpiresAtUtc
            };

            await _unitOfWork.RefreshTokens.AddAsync(replacementToken, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        var response = new AuthTokensResponseDto(
            accessToken,
            accessTokenExpiresAtUtc,
            newRawRefreshToken,
            newRefreshTokenExpiresAtUtc);

        return Result<AuthTokensResponseDto>.Success(response, 200);
    }
}
