using System.ComponentModel.DataAnnotations;

namespace Mesh247.Application.Common.Options;

public sealed class CheckInRetryOptions
{
    public const string SectionName = "CheckInRetry";

    [Range(1, 100)]
    public int MaxAttempts { get; set; } = 3;

    public bool IsValid() => MaxAttempts >= 1;
}
