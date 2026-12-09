using Mesh247.Domain.Common;
using Mesh247.Domain.Enums;

namespace Mesh247.Domain.Entities;

public class CheckInProfileSnapshot : BaseEntity
{
    public Guid CheckInId { get; init; }

    public Gender Gender { get; init; }

    public CompanyType CompanyType { get; init; }

    public int Designation { get; init; }

    public decimal WorkHoursPerDay { get; init; }

    public bool WfhSetupAvailable { get; init; }

    public DateTime CapturedAtUtc { get; init; } = DateTime.UtcNow;

    public CheckIn CheckIn { get; init; } = null!;
}
