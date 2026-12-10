using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.CheckIns;

namespace Mesh247.Application.Features.CheckIns.Queries.GetCheckInHistory;

public sealed record GetCheckInHistoryQuery(
    string UserId,
    int Page = 1,
    int PageSize = 20,
    string? Status = null) : IRequest<Result<PagedResult<CheckInHistoryItemDto>>>;
