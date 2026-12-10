using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.WorkProfiles;

namespace Mesh247.Application.Features.WorkProfiles.Commands.UpdateMyWorkProfile;

public sealed record UpdateMyWorkProfileCommand(
    string UserId,
    string Gender,
    string CompanyType,
    int Designation,
    decimal WorkHoursPerDay,
    string WfhSetupAvailable) : IRequest<Result<WorkProfileResponseDto>>;
