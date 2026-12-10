using Mesh247.Application.Interfaces.Repositories;
using Mesh247.Domain.Entities;
using Mesh247.Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Mesh247.Infrastructure.Persistence.Repositories;

public class WorkProfileRepository : Repository<WorkProfile>, IWorkProfileRepository
{
    public WorkProfileRepository(ApplicationDbContext dbContext)
        : base(dbContext)
    {
    }

    public async Task<WorkProfile?> GetByUserIdAsync(
        string userId,
        bool trackChanges = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<WorkProfile> query = DbSet;
        if (!trackChanges)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            wp => wp.UserId == userId,
            cancellationToken);
    }

    public async Task<bool> ExistsByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet.AnyAsync(
            wp => wp.UserId == userId,
            cancellationToken);
    }
}
