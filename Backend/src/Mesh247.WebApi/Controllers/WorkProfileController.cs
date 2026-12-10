using MediatR;
using Mesh247.Application.Dtos.WorkProfiles;
using Mesh247.Application.Features.WorkProfiles.Commands.CreateWorkProfile;
using Mesh247.Application.Features.WorkProfiles.Commands.UpdateMyWorkProfile;
using Mesh247.Application.Features.WorkProfiles.Queries.GetMyWorkProfile;
using Mesh247.WebApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mesh247.WebApi.Controllers;

[Authorize]
[Route("api/work-profile")]
public sealed class WorkProfileController : ApiControllerBase
{
    private readonly ISender _sender;

    public WorkProfileController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Creates a Work Profile for the authenticated employee.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(WorkProfileResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateWorkProfileRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var command = new CreateWorkProfileCommand(
            userId,
            request.Gender,
            request.CompanyType,
            request.Designation,
            request.WorkHoursPerDay,
            request.WfhSetupAvailable);

        var result = await _sender.Send(command, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>
    /// Retrieves the authenticated employee's Work Profile.
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(WorkProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var query = new GetMyWorkProfileQuery(userId);
        var result = await _sender.Send(query, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>
    /// Updates the authenticated employee's Work Profile.
    /// </summary>
    [HttpPut("me")]
    [ProducesResponseType(typeof(WorkProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMe(
        [FromBody] UpdateWorkProfileRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var command = new UpdateMyWorkProfileCommand(
            userId,
            request.Gender,
            request.CompanyType,
            request.Designation,
            request.WorkHoursPerDay,
            request.WfhSetupAvailable);

        var result = await _sender.Send(command, cancellationToken);
        return ToActionResult(result);
    }
}
