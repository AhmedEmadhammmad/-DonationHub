using DonationHub.Api.Infrastructure;
using DonationHub.Domain.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace DonationHub.Api.Extensions;

/// <summary>
/// Maps Result and Result&lt;T&gt; instances directly to standard ASP.NET Core ActionResults
/// and RFC 9457 ProblemDetails representations upon failure.
/// </summary>
public static class ResultExtensions
{
    public static IActionResult ToActionResult(this Result result, ControllerBase controller)
    {
        if (result.IsSuccess)
        {
            return controller.NoContent();
        }

        return ApiProblemDetails.ToObjectResult(result.Error, ApiProblemDetails.ResolveTraceId(controller.HttpContext));
    }

    public static IActionResult ToActionResult<T>(this Result<T> result, ControllerBase controller)
    {
        if (result.IsSuccess)
        {
            return controller.Ok(result.Value);
        }

        return ApiProblemDetails.ToObjectResult(result.Error, ApiProblemDetails.ResolveTraceId(controller.HttpContext));
    }

    public static IActionResult ToCreatedAtActionResult<T>(
        this Result<T> result,
        ControllerBase controller,
        string actionName,
        object routeValues)
    {
        if (result.IsSuccess)
        {
            return controller.CreatedAtAction(actionName, routeValues, result.Value);
        }

        return ApiProblemDetails.ToObjectResult(result.Error, ApiProblemDetails.ResolveTraceId(controller.HttpContext));
    }
}
