using Mesh247.Application.Dtos.WorkProfiles;

namespace Mesh247.Application.Dtos.Profile;

public sealed record UserProfileResponseDto(
    string FullName,
    string Email,
    DateTime CreatedAtUtc,
    WorkProfileResponseDto? WorkProfile);
