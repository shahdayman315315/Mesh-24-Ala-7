using MediatR;
using Mesh247.Application.Common.Exceptions;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.WorkProfiles;
using Mesh247.Application.Interfaces;
using Mesh247.Domain.Entities;

namespace Mesh247.Application.Features.WorkProfiles.Commands.CreateWorkProfile;

public sealed class CreateWorkProfileCommandHandler
    : IRequestHandler<CreateWorkProfileCommand, Result<WorkProfileResponseDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateWorkProfileCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<WorkProfileResponseDto>> Handle(
        CreateWorkProfileCommand request,
        CancellationToken cancellationToken)
    {
        var alreadyExists = await _unitOfWork.WorkProfiles.ExistsByUserIdAsync(
            request.UserId,
            cancellationToken);

        if (alreadyExists)
        {
            return Result<WorkProfileResponseDto>.Failure(
                "Work profile already exists",
                "A work profile has already been created for the authenticated user.",
                409);
        }

        WorkProfileMapping.TryParseGender(request.Gender, out var gender);
        WorkProfileMapping.TryParseCompanyType(request.CompanyType, out var companyType);
        WorkProfileMapping.TryParseWfhSetup(request.WfhSetupAvailable, out var wfhSetupAvailable);

        var utcNow = DateTime.UtcNow;
        var profile = new WorkProfile
        {
            UserId = request.UserId,
            Gender = gender,
            CompanyType = companyType,
            Designation = request.Designation,
            WorkHoursPerDay = request.WorkHoursPerDay,
            WfhSetupAvailable = wfhSetupAvailable,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow
        };

        try
        {
            await _unitOfWork.WorkProfiles.AddAsync(profile, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateRecordException)
        {
            return Result<WorkProfileResponseDto>.Failure(
                "Work profile already exists",
                "A work profile has already been created for the authenticated user.",
                409);
        }

        return Result<WorkProfileResponseDto>.Success(
            WorkProfileMapping.ToResponseDto(profile),
            201);
    }
}
