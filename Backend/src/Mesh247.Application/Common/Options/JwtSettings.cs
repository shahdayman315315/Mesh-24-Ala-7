using System.ComponentModel.DataAnnotations;

namespace Mesh247.Application.Common.Options;

public sealed class JwtSettings
{
    public const string SectionName = "JwtSettings";

    [Required]
    [MinLength(32)]
    public string SecretKey { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    [Range(1, 1440)]
    public int DurationInMinutes { get; set; } = 60;

    [Range(1, 90)]
    public int RefreshTokenDurationInDays { get; set; } = 7;
}
