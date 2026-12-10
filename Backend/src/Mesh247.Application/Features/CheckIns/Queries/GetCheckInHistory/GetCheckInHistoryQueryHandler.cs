using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.CheckIns;
using Mesh247.Application.Interfaces;
using Mesh247.Domain.Enums;

namespace Mesh247.Application.Features.CheckIns.Queries.GetCheckInHistory;

public sealed class GetCheckInHistoryQueryHandler
    : IRequestHandler<GetCheckInHistoryQuery, Result<PagedResult<CheckInHistoryItemDto>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetCheckInHistoryQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<PagedResult<CheckInHistoryItemDto>>> Handle(
        GetCheckInHistoryQuery request,
        CancellationToken cancellationToken)
    {
        ProcessingStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(request.Status) &&
            CheckInMapping.TryParseProcessingStatus(request.Status, out var parsedStatus))
        {
            statusFilter = parsedStatus;
        }

        var (items, totalCount) = await _unitOfWork.CheckIns.GetPagedByUserIdAsync(
            request.UserId,
            statusFilter,
            request.Page,
            request.PageSize,
            cancellationToken);

        var mapped = items.Select(CheckInMapping.ToHistoryItemDto).ToList();

        var pagedResult = new PagedResult<CheckInHistoryItemDto>(
            mapped,
            request.Page,
            request.PageSize,
            totalCount);

        return Result<PagedResult<CheckInHistoryItemDto>>.Success(pagedResult, 200);
    }
}
