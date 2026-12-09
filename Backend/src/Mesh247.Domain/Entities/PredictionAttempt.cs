using Mesh247.Domain.Common;
using Mesh247.Domain.Enums;

namespace Mesh247.Domain.Entities;

public class PredictionAttempt : BaseEntity
{
    public Guid CheckInId { get; set; }

    public int AttemptNumber { get; set; }

    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAtUtc { get; set; }

    public PredictionAttemptOutcome? Outcome { get; set; }

    public int? HttpStatusCode { get; set; }

    public string? ErrorCode { get; set; }

    public string? ModelName { get; set; }

    public string? ModelVersion { get; set; }

    public CheckIn CheckIn { get; set; } = null!;
}
