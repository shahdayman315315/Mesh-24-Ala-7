using Mesh247.Domain.Common;
using Mesh247.Domain.Enums;

namespace Mesh247.Domain.Entities;

public class CheckIn : BaseEntity
{
    public string UserId { get; init; } = string.Empty;

    public DateTime SubmittedAtUtc { get; init; } = DateTime.UtcNow;

    public DateOnly? SubmissionDateLocal { get; init; }

    public double MentalFatigueScore { get; init; }

    public int ResourceAllocation { get; init; }

    public ProcessingStatus ProcessingStatus { get; set; } = ProcessingStatus.Pending;

    public int AttemptCount { get; set; }

    public DateTime? LastProcessingAttemptAtUtc { get; set; }

    public DateTime? ProcessingCompletedAtUtc { get; set; }

    public string? LastErrorCode { get; set; }

    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;

    public ApplicationUser User { get; init; } = null!;

    public CheckInProfileSnapshot ProfileSnapshot { get; init; } = null!;

    public Prediction? Prediction { get; set; }

    public ICollection<PredictionAttempt> PredictionAttempts { get; set; } = new List<PredictionAttempt>();
}
