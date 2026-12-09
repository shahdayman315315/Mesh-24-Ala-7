using Mesh247.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace Mesh247.WebApi.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult ToActionResult<T>(Result<T> result)
    {
        if (result.IsSuccess)
        {
            return result.StatusCode switch
            {
                StatusCodes.Status201Created => StatusCode(StatusCodes.Status201Created, result.Data),
                StatusCodes.Status204NoContent => NoContent(),
                _ => StatusCode(result.StatusCode, result.Data)
            };
        }

        return CreateErrorResponse(result);
    }

    protected IActionResult ToActionResult(Result result)
    {
        if (result.IsSuccess)
        {
            return StatusCode(result.StatusCode);
        }

        return CreateErrorResponse(result);
    }

    private IActionResult CreateErrorResponse(Result result)
    {
        if (result.ValidationErrors is { Count: > 0 })
        {
            var validationProblem = new ValidationProblemDetails(result.ValidationErrors)
            {
                Status = result.StatusCode,
                Title = result.ErrorTitle ?? "One or more validation errors occurred.",
                Detail = result.ErrorDetail,
                Instance = HttpContext.Request.Path
            };
            validationProblem.Extensions["traceId"] = HttpContext.TraceIdentifier;

            return new ObjectResult(validationProblem)
            {
                StatusCode = result.StatusCode
            };
        }

        var problemDetails = new ProblemDetails
        {
            Status = result.StatusCode,
            Title = result.ErrorTitle ?? "Request failed",
            Detail = result.ErrorDetail,
            Instance = HttpContext.Request.Path
        };
        problemDetails.Extensions["traceId"] = HttpContext.TraceIdentifier;

        return new ObjectResult(problemDetails)
        {
            StatusCode = result.StatusCode
        };
    }
}
