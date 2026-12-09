using Mesh247.Domain.Entities;

namespace Mesh247.Application.Interfaces.Repositories;

public interface IRefreshTokenRepository : IRepository<RefreshToken>
{
    Task<RefreshToken?> GetByTokenHashAsync(
        string tokenHash,
        bool trackChanges = false,
        CancellationToken cancellationToken = default);

    Task RevokeActiveTokensByUserIdAsync(
        string userId,
        DateTime revokedAtUtc,
        CancellationToken cancellationToken = default);
}
