using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Auth;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;
using DomainRefreshToken = Mesh247.Domain.Entities.RefreshToken;

namespace Mesh247.Application.Features.Authentication.Commands.Login;

public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, Result<AuthTokensResponseDto>>
{
    private readonly IIdentityAuthService _identityAuthService;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;

    public LoginCommandHandler(
        IIdentityAuthService identityAuthService,
        ITokenService tokenService,
        IUnitOfWork unitOfWork)
    {
        _identityAuthService = identityAuthService;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<AuthTokensResponseDto>> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _identityAuthService.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is null)
        {
            return Result<AuthTokensResponseDto>.Failure(
                "Authentication failed",
                "Invalid email or password.",
                401);
        }

        var signInStatus = await _identityAuthService.CheckPasswordSignInAsync(
            user,
            request.Password,
            cancellationToken);

        if (signInStatus == PasswordVerificationStatus.LockedOut)
        {
            return Result<AuthTokensResponseDto>.Failure(
                "Account locked",
                "This account is temporarily locked due to multiple failed sign-in attempts. Please try again later.",
                423);
        }

        if (signInStatus != PasswordVerificationStatus.Succeeded)
        {
            return Result<AuthTokensResponseDto>.Failure(
                "Authentication failed",
                "Invalid email or password.",
                401);
        }

        var utcNow = DateTime.UtcNow;
        var accessToken = _tokenService.GenerateAccessToken(user);
        var accessTokenExpiresAtUtc = _tokenService.GetAccessTokenExpirationUtc(utcNow);

        var rawRefreshToken = _tokenService.GenerateRefreshToken();
        var refreshTokenHash = _tokenService.HashRefreshToken(rawRefreshToken);
        var refreshTokenExpiresAtUtc = _tokenService.GetRefreshTokenExpirationUtc(utcNow);

        var refreshTokenEntity = new DomainRefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshTokenHash,
            CreatedAtUtc = utcNow,
            ExpiresAtUtc = refreshTokenExpiresAtUtc
        };

        await _unitOfWork.RefreshTokens.AddAsync(refreshTokenEntity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var response = new AuthTokensResponseDto(
            accessToken,
            accessTokenExpiresAtUtc,
            rawRefreshToken,
            refreshTokenExpiresAtUtc);

        return Result<AuthTokensResponseDto>.Success(response, 200);
    }
}
