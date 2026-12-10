using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.CheckIns;
using Mesh247.Application.Interfaces;

namespace Mesh247.Application.Features.CheckIns.Queries.GetCheckInById;

public sealed class GetCheckInByIdQueryHandler
    : IRequestHandler<GetCheckInByIdQuery, Result<CheckInResponseDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetCheckInByIdQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<CheckInResponseDto>> Handle(
        GetCheckInByIdQuery request,
        CancellationToken cancellationToken)
    {
        var checkIn = await _unitOfWork.CheckIns.GetByIdAndUserIdWithSnapshotAsync(
            request.CheckInId,
            request.UserId,
            cancellationToken);

        if (checkIn is null || checkIn.ProfileSnapshot is null)
        {
            return Result<CheckInResponseDto>.Failure(
                "Check-in not found",
                "The requested Check-in was not found.",
                404);
        }

        return Result<CheckInResponseDto>.Success(
            CheckInMapping.ToResponseDto(checkIn, checkIn.ProfileSnapshot),
            200);
    }
}
