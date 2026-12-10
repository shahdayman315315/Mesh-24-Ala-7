using MediatR;
using Mesh247.Application.Dtos.Dashboard;
using Mesh247.Application.Features.Dashboard.Queries.GetDashboard;
using Mesh247.WebApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mesh247.WebApi.Controllers;

[Authorize]
[Route("api/dashboard")]
public sealed class DashboardController : ApiControllerBase
{
    private readonly ISender _sender;

    public DashboardController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Returns the authenticated employee's Home dashboard summary in a single request,
    /// including latest Check-in status and the two most recent completed predictions.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(DashboardResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var query = new GetDashboardQuery(userId);
        var result = await _sender.Send(query, cancellationToken);
        return ToActionResult(result);
    }
}
