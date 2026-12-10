using FluentValidation;

namespace Mesh247.Application.Features.CheckIns.Commands.RetryCheckIn;

public sealed class RetryCheckInCommandValidator : AbstractValidator<RetryCheckInCommand>
{
    public RetryCheckInCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.CheckInId)
            .NotEmpty();
    }
}
