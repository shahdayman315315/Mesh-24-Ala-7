using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.WorkProfiles;
using Mesh247.Application.Interfaces;

namespace Mesh247.Application.Features.WorkProfiles.Queries.GetMyWorkProfile;

public sealed class GetMyWorkProfileQueryHandler
    : IRequestHandler<GetMyWorkProfileQuery, Result<WorkProfileResponseDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetMyWorkProfileQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<WorkProfileResponseDto>> Handle(
        GetMyWorkProfileQuery request,
        CancellationToken cancellationToken)
    {
        var profile = await _unitOfWork.WorkProfiles.GetByUserIdAsync(
            request.UserId,
            trackChanges: false,
            cancellationToken);

        if (profile is null)
        {
            return Result<WorkProfileResponseDto>.Failure(
                "Work profile not found",
                "No work profile exists for the authenticated user.",
                404);
        }

        return Result<WorkProfileResponseDto>.Success(
            WorkProfileMapping.ToResponseDto(profile),
            200);
    }
}
