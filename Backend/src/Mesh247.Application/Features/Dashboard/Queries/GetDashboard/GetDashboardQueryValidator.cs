using FluentValidation;

namespace Mesh247.Application.Features.Dashboard.Queries.GetDashboard;

public sealed class GetDashboardQueryValidator : AbstractValidator<GetDashboardQuery>
{
    public GetDashboardQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("Authenticated user identifier is required.");
    }
}
