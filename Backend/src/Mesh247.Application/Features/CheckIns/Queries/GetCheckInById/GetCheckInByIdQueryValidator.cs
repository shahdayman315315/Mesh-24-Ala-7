using FluentValidation;

namespace Mesh247.Application.Features.CheckIns.Queries.GetCheckInById;

public sealed class GetCheckInByIdQueryValidator : AbstractValidator<GetCheckInByIdQuery>
{
    public GetCheckInByIdQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("Authenticated user identifier is required.");

        RuleFor(x => x.CheckInId)
            .NotEmpty().WithMessage("CheckInId is required.");
    }
}
