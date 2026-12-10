using Mesh247.Application.Interfaces.Repositories;

namespace Mesh247.Application.Interfaces;

public interface IUnitOfWork
{
    IRefreshTokenRepository RefreshTokens { get; }

    IPasswordResetOtpRepository PasswordResetOtps { get; }

    IWorkProfileRepository WorkProfiles { get; }

    ICheckInRepository CheckIns { get; }

    IRepository<TEntity> Repository<TEntity>() where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default);
}
