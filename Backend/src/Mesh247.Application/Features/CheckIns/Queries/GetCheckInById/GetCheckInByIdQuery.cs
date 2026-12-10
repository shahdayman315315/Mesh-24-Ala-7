using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.CheckIns;

namespace Mesh247.Application.Features.CheckIns.Queries.GetCheckInById;

public sealed record GetCheckInByIdQuery(
    string UserId,
    Guid CheckInId) : IRequest<Result<CheckInResponseDto>>;
