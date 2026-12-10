using FluentValidation;

namespace Mesh247.Application.Features.Profile.Queries.GetMyProfile;

public sealed class GetMyProfileQueryValidator : AbstractValidator<GetMyProfileQuery>
{
    public GetMyProfileQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("Authenticated user identifier is required.");
    }
}
