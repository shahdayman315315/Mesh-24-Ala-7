using FluentValidation;

namespace Mesh247.Application.Features.WorkProfiles.Commands.UpdateMyWorkProfile;

public sealed class UpdateMyWorkProfileCommandValidator : AbstractValidator<UpdateMyWorkProfileCommand>
{
    public UpdateMyWorkProfileCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("Authenticated user identifier is required.");

        RuleFor(x => x.Gender)
            .NotEmpty().WithMessage("Gender is required.")
            .Must(v => WorkProfileMapping.TryParseGender(v, out _))
            .WithMessage("Gender must be either 'Female' or 'Male'.");

        RuleFor(x => x.CompanyType)
            .NotEmpty().WithMessage("CompanyType is required.")
            .Must(v => WorkProfileMapping.TryParseCompanyType(v, out _))
            .WithMessage("CompanyType must be either 'Product' or 'Service'.");

        RuleFor(x => x.Designation)
            .InclusiveBetween(0, 5)
            .WithMessage("Designation must be an integer between 0 and 5.");

        RuleFor(x => x.WorkHoursPerDay)
            .GreaterThanOrEqualTo(0)
            .WithMessage("WorkHoursPerDay must be a valid non-negative number.")
            .PrecisionScale(5, 2, ignoreTrailingZeros: true)
            .WithMessage("WorkHoursPerDay must fit within 5 total digits and at most 2 decimal places.");

        RuleFor(x => x.WfhSetupAvailable)
            .NotEmpty().WithMessage("WfhSetupAvailable is required.")
            .Must(v => WorkProfileMapping.TryParseWfhSetup(v, out _))
            .WithMessage("WfhSetupAvailable must be either 'Yes' or 'No'.");
    }
}
