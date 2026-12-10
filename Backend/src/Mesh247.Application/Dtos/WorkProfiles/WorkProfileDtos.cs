namespace Mesh247.Application.Dtos.WorkProfiles;

public sealed record CreateWorkProfileRequestDto(
    string Gender,
    string CompanyType,
    int Designation,
    decimal WorkHoursPerDay,
    string WfhSetupAvailable);

public sealed record UpdateWorkProfileRequestDto(
    string Gender,
    string CompanyType,
    int Designation,
    decimal WorkHoursPerDay,
    string WfhSetupAvailable);

public sealed record WorkProfileResponseDto(
    string Gender,
    string CompanyType,
    int Designation,
    decimal WorkHoursPerDay,
    string WfhSetupAvailable,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
