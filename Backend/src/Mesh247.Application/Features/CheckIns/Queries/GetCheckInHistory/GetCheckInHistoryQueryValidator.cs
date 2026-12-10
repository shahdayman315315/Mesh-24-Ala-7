using FluentValidation;

namespace Mesh247.Application.Features.CheckIns.Queries.GetCheckInHistory;

public sealed class GetCheckInHistoryQueryValidator : AbstractValidator<GetCheckInHistoryQuery>
{
    public GetCheckInHistoryQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("Authenticated user identifier is required.");

        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be greater than or equal to 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("PageSize must be between 1 and 100.");

        RuleFor(x => x.Status)
            .Must(v => string.IsNullOrWhiteSpace(v) || CheckInMapping.TryParseProcessingStatus(v, out _))
            .WithMessage("Status must be one of: Pending, Processing, Completed, Failed.");
    }
}
