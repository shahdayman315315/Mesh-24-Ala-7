using Mesh247.Domain.Common;
using Mesh247.Domain.Enums;

namespace Mesh247.Domain.Entities;

public class WorkProfile : BaseEntity
{
    public string UserId { get; set; } = string.Empty;

    public Gender Gender { get; set; }

    public CompanyType CompanyType { get; set; }

    public int Designation { get; set; }

    public decimal WorkHoursPerDay { get; set; }

    public bool WfhSetupAvailable { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}
