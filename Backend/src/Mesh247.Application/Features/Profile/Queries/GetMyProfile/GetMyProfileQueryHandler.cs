using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Profile;
using Mesh247.Application.Features.WorkProfiles;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;

namespace Mesh247.Application.Features.Profile.Queries.GetMyProfile;

public sealed class GetMyProfileQueryHandler
    : IRequestHandler<GetMyProfileQuery, Result<UserProfileResponseDto>>
{
    private readonly IIdentityAuthService _identityAuthService;
    private readonly IUnitOfWork _unitOfWork;

    public GetMyProfileQueryHandler(
        IIdentityAuthService identityAuthService,
        IUnitOfWork unitOfWork)
    {
        _identityAuthService = identityAuthService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UserProfileResponseDto>> Handle(
        GetMyProfileQuery request,
        CancellationToken cancellationToken)
    {
        var user = await _identityAuthService.FindByIdAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            return Result<UserProfileResponseDto>.Failure(
                "User not found",
                "The authenticated user account could not be found.",
                404);
        }

        var workProfile = await _unitOfWork.WorkProfiles.GetByUserIdAsync(
            request.UserId,
            trackChanges: false,
            cancellationToken);

        var response = new UserProfileResponseDto(
            user.FullName,
            user.Email ?? string.Empty,
            DateTime.SpecifyKind(user.CreatedAtUtc, DateTimeKind.Utc),
            workProfile is null ? null : WorkProfileMapping.ToResponseDto(workProfile));

        return Result<UserProfileResponseDto>.Success(response, 200);
    }
}
