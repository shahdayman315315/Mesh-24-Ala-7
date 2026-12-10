using Mesh247.Domain.Entities;

namespace Mesh247.Application.Interfaces.Repositories;

public interface IWorkProfileRepository : IRepository<WorkProfile>
{
    Task<WorkProfile?> GetByUserIdAsync(
        string userId,
        bool trackChanges = false,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default);
}
