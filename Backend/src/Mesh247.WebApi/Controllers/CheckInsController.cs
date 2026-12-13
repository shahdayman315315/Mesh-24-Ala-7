using MediatR;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.CheckIns;
using Mesh247.Application.Features.CheckIns.Commands.RetryCheckIn;
using Mesh247.Application.Features.CheckIns.Commands.SubmitCheckIn;
using Mesh247.Application.Features.CheckIns.Queries.GetCheckInById;
using Mesh247.Application.Features.CheckIns.Queries.GetCheckInHistory;
using Mesh247.WebApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mesh247.WebApi.Controllers;

[Authorize]
[Route("api/check-ins")]
public sealed class CheckInsController : ApiControllerBase
{
    private readonly ISender _sender;

    public CheckInsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Submits a new immutable Check-in and captures a Work Profile snapshot atomically.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(CheckInResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Submit(
        [FromBody] SubmitCheckInRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var command = new SubmitCheckInCommand(
            userId,
            request.MentalFatigueScore,
            request.ResourceAllocation);

        var result = await _sender.Send(command, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>
    /// Retrieves the authenticated employee's paginated Check-in history, newest first.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<CheckInHistoryItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetRequiredUserId();
        var query = new GetCheckInHistoryQuery(userId, page, pageSize, status);
        var result = await _sender.Send(query, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>
    /// Retrieves a single Check-in and its captured profile snapshot owned by the authenticated employee.
    /// </summary>
    [HttpGet("{checkInId:guid}")]
    [ProducesResponseType(typeof(CheckInResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid checkInId,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var query = new GetCheckInByIdQuery(userId, checkInId);
        var result = await _sender.Send(query, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>
    /// Retries ML prediction for a previously failed Check-in owned by the authenticated employee,
    /// reusing the original Check-in answers and immutable profile snapshot.
    /// </summary>
    [HttpPost("{checkInId:guid}/retry")]
    [ProducesResponseType(typeof(CheckInResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Retry(
        [FromRoute] Guid checkInId,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var command = new RetryCheckInCommand(userId, checkInId);
        var result = await _sender.Send(command, cancellationToken);
        return ToActionResult(result);
    }
}
