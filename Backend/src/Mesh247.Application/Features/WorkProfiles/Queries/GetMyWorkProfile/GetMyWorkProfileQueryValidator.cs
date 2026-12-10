using FluentValidation;

namespace Mesh247.Application.Features.WorkProfiles.Queries.GetMyWorkProfile;

public sealed class GetMyWorkProfileQueryValidator : AbstractValidator<GetMyWorkProfileQuery>
{
    public GetMyWorkProfileQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("Authenticated user identifier is required.");
    }
}
