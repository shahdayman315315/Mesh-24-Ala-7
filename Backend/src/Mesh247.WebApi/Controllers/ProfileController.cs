using MediatR;
using Mesh247.Application.Dtos.Profile;
using Mesh247.Application.Features.Profile.Queries.GetMyProfile;
using Mesh247.WebApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mesh247.WebApi.Controllers;

[Authorize]
[Route("api/profile")]
public sealed class ProfileController : ApiControllerBase
{
    private readonly ISender _sender;

    public ProfileController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Returns the authenticated employee's account summary and optional Work Profile.
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var query = new GetMyProfileQuery(userId);
        var result = await _sender.Send(query, cancellationToken);
        return ToActionResult(result);
    }
}
