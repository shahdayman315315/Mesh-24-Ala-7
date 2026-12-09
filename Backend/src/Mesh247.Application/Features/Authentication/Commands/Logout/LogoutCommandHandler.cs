using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;

namespace Mesh247.Application.Features.Authentication.Commands.Logout;

public sealed class LogoutCommandHandler : IRequestHandler<LogoutCommand, Result>
{
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;

    public LogoutCommandHandler(
        ITokenService tokenService,
        IUnitOfWork unitOfWork)
    {
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var tokenHash = _tokenService.HashRefreshToken(request.RefreshToken);
        var storedToken = await _unitOfWork.RefreshTokens.GetByTokenHashAsync(
            tokenHash,
            trackChanges: true,
            cancellationToken);

        if (storedToken is not null &&
            string.Equals(storedToken.UserId, request.UserId, StringComparison.Ordinal) &&
            !storedToken.IsRevoked)
        {
            storedToken.RevokedAtUtc = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success(204);
    }
}
