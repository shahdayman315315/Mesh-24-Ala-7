using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.CheckIns;

namespace Mesh247.Application.Features.CheckIns.Commands.RetryCheckIn;

public sealed record RetryCheckInCommand(
    string UserId,
    Guid CheckInId) : IRequest<Result<CheckInResponseDto>>;
