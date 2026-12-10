using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.CheckIns;

namespace Mesh247.Application.Features.CheckIns.Commands.SubmitCheckIn;

public sealed record SubmitCheckInCommand(
    string UserId,
    double MentalFatigueScore,
    int ResourceAllocation) : IRequest<Result<CheckInResponseDto>>;
