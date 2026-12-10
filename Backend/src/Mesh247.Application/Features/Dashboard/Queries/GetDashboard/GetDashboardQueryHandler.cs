using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Dashboard;
using Mesh247.Application.Interfaces;

namespace Mesh247.Application.Features.Dashboard.Queries.GetDashboard;

public sealed class GetDashboardQueryHandler
    : IRequestHandler<GetDashboardQuery, Result<DashboardResponseDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetDashboardQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<DashboardResponseDto>> Handle(
        GetDashboardQuery request,
        CancellationToken cancellationToken)
    {
        var latestCheckIn = await _unitOfWork.CheckIns.GetLatestCheckInForDashboardAsync(
            request.UserId,
            cancellationToken);

        var completedPredictions = await _unitOfWork.CheckIns.GetLatestCompletedPredictionsForDashboardAsync(
            request.UserId,
            count: 2,
            cancellationToken);

        var latestPrediction = completedPredictions.Count > 0 ? completedPredictions[0] : null;
        var previousPrediction = completedPredictions.Count > 1 ? completedPredictions[1] : null;

        double? burnRateScoreDifference = latestPrediction is not null && previousPrediction is not null
            ? latestPrediction.BurnRateScore - previousPrediction.BurnRateScore
            : null;

        var response = new DashboardResponseDto(
            latestCheckIn,
            latestPrediction,
            previousPrediction,
            burnRateScoreDifference);

        return Result<DashboardResponseDto>.Success(response, 200);
    }
}
