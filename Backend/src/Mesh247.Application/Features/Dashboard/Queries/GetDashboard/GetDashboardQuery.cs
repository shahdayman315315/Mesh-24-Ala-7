using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.Dashboard;

namespace Mesh247.Application.Features.Dashboard.Queries.GetDashboard;

public sealed record GetDashboardQuery(string UserId) : IRequest<Result<DashboardResponseDto>>;
