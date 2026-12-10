using Mesh247.Application.Dtos.WorkProfiles;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;

namespace Mesh247.Application.Features.WorkProfiles;

internal static class WorkProfileMapping
{
    public static bool TryParseGender(string? value, out Gender gender)
    {
        gender = default;
        if (string.IsNullOrWhiteSpace(value) || int.TryParse(value.Trim(), out _))
        {
            return false;
        }

        return Enum.TryParse(value.Trim(), ignoreCase: true, out gender) && Enum.IsDefined(gender);
    }

    public static bool TryParseCompanyType(string? value, out CompanyType companyType)
    {
        companyType = default;
        if (string.IsNullOrWhiteSpace(value) || int.TryParse(value.Trim(), out _))
        {
            return false;
        }

        return Enum.TryParse(value.Trim(), ignoreCase: true, out companyType) && Enum.IsDefined(companyType);
    }

    public static bool TryParseWfhSetup(string? value, out bool wfhSetupAvailable)
    {
        wfhSetupAvailable = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.Trim();
        if (string.Equals(trimmed, "Yes", StringComparison.OrdinalIgnoreCase))
        {
            wfhSetupAvailable = true;
            return true;
        }

        if (string.Equals(trimmed, "No", StringComparison.OrdinalIgnoreCase))
        {
            wfhSetupAvailable = false;
            return true;
        }

        return false;
    }

    public static WorkProfileResponseDto ToResponseDto(WorkProfile entity) =>
        new(
            entity.Gender.ToString(),
            entity.CompanyType.ToString(),
            entity.Designation,
            entity.WorkHoursPerDay,
            entity.WfhSetupAvailable ? "Yes" : "No",
            DateTime.SpecifyKind(entity.CreatedAtUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(entity.UpdatedAtUtc, DateTimeKind.Utc));
}
