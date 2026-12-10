using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.WorkProfiles;
using Mesh247.Application.Interfaces;

namespace Mesh247.Application.Features.WorkProfiles.Commands.UpdateMyWorkProfile;

public sealed class UpdateMyWorkProfileCommandHandler
    : IRequestHandler<UpdateMyWorkProfileCommand, Result<WorkProfileResponseDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public UpdateMyWorkProfileCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<WorkProfileResponseDto>> Handle(
        UpdateMyWorkProfileCommand request,
        CancellationToken cancellationToken)
    {
        var profile = await _unitOfWork.WorkProfiles.GetByUserIdAsync(
            request.UserId,
            trackChanges: true,
            cancellationToken);

        if (profile is null)
        {
            return Result<WorkProfileResponseDto>.Failure(
                "Work profile not found",
                "No work profile exists for the authenticated user.",
                404);
        }

        WorkProfileMapping.TryParseGender(request.Gender, out var gender);
        WorkProfileMapping.TryParseCompanyType(request.CompanyType, out var companyType);
        WorkProfileMapping.TryParseWfhSetup(request.WfhSetupAvailable, out var wfhSetupAvailable);

        profile.Gender = gender;
        profile.CompanyType = companyType;
        profile.Designation = request.Designation;
        profile.WorkHoursPerDay = request.WorkHoursPerDay;
        profile.WfhSetupAvailable = wfhSetupAvailable;
        profile.UpdatedAtUtc = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<WorkProfileResponseDto>.Success(
            WorkProfileMapping.ToResponseDto(profile),
            200);
    }
}
