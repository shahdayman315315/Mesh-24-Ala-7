using Mesh247.Domain.Entities;

namespace Mesh247.Application.Interfaces.Services;

public interface ITokenService
{
    string GenerateAccessToken(ApplicationUser user);

    DateTime GetAccessTokenExpirationUtc(DateTime utcNow);

    string GenerateRefreshToken();

    string HashRefreshToken(string rawRefreshToken);

    DateTime GetRefreshTokenExpirationUtc(DateTime utcNow);
}
