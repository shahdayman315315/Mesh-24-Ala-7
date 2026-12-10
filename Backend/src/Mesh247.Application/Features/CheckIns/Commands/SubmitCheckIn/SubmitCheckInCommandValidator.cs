using FluentValidation;

namespace Mesh247.Application.Features.CheckIns.Commands.SubmitCheckIn;

public sealed class SubmitCheckInCommandValidator : AbstractValidator<SubmitCheckInCommand>
{
    public SubmitCheckInCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("Authenticated user identifier is required.");

        RuleFor(x => x.MentalFatigueScore)
            .Must(double.IsFinite)
            .WithMessage("MentalFatigueScore must be a finite numeric value.")
            .InclusiveBetween(0.0, 10.0)
            .WithMessage("MentalFatigueScore must be between 0.0 and 10.0.");

        RuleFor(x => x.ResourceAllocation)
            .InclusiveBetween(1, 10)
            .WithMessage("ResourceAllocation must be an integer between 1 and 10.");
    }
}
