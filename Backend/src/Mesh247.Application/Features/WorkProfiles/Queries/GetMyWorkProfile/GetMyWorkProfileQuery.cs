using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.WorkProfiles;

namespace Mesh247.Application.Features.WorkProfiles.Queries.GetMyWorkProfile;

public sealed record GetMyWorkProfileQuery(string UserId) : IRequest<Result<WorkProfileResponseDto>>;
