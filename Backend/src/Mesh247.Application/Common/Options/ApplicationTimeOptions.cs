using System.ComponentModel.DataAnnotations;

namespace Mesh247.Application.Common.Options;

public sealed class ApplicationTimeOptions
{
    public const string SectionName = "ApplicationTime";

    /// <summary>
    /// Application calendar timezone used for daily business rules (default: Africa/Cairo — Egypt local time).
    /// </summary>
    [Required]
    public string TimeZoneId { get; set; } = "Africa/Cairo";
}
