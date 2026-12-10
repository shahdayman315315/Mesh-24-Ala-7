using System.Collections.Concurrent;
using Mesh247.Application.Common.Exceptions;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Repositories;
using Mesh247.Infrastructure.Persistence.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Mesh247.Infrastructure.Persistence.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private const int SqlUniqueIndexViolation = 2601;
    private const int SqlUniqueConstraintViolation = 2627;

    private readonly ApplicationDbContext _context;
    private readonly ConcurrentDictionary<Type, object> _repositories = new();

    public IRefreshTokenRepository RefreshTokens { get; }

    public IPasswordResetOtpRepository PasswordResetOtps { get; }

    public IWorkProfileRepository WorkProfiles { get; }

    public ICheckInRepository CheckIns { get; }

    public UnitOfWork(
        ApplicationDbContext context,
        IRefreshTokenRepository refreshTokens,
        IPasswordResetOtpRepository passwordResetOtps,
        IWorkProfileRepository workProfiles,
        ICheckInRepository checkIns)
    {
        _context = context;
        RefreshTokens = refreshTokens;
        PasswordResetOtps = passwordResetOtps;
        WorkProfiles = workProfiles;
        CheckIns = checkIns;
    }

    public IRepository<TEntity> Repository<TEntity>() where TEntity : class
    {
        return (IRepository<TEntity>)_repositories.GetOrAdd(
            typeof(TEntity),
            _ => new Repository<TEntity>(_context));
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new DuplicateRecordException(
                "A record with the same unique key already exists.",
                ex);
        }
    }

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        var executionStrategy = _context.Database.CreateExecutionStrategy();

        await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                await action(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqlException sqlEx &&
               (sqlEx.Number == SqlUniqueIndexViolation || sqlEx.Number == SqlUniqueConstraintViolation);
    }
}
