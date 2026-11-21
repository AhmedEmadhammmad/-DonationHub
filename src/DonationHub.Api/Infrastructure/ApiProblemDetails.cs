using System.Diagnostics;
using DonationHub.Domain.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace DonationHub.Api.Infrastructure;

/// <summary>
/// Single place that builds RFC 9457 ProblemDetails payloads with the DonationHub
/// <c>code</c>, <c>traceId</c> and optional field-level <c>errors</c> extensions.
/// Used by Result mapping, model-binding failures and authentication challenges so
/// every error response has the same shape.
/// </summary>
public static class ApiProblemDetails
{
    /// <summary>Media type required by RFC 9457.</summary>
    public const string ContentType = "application/problem+json";

    /// <summary>
    /// Builds an <see cref="ObjectResult"/> for a catalogue error.
    /// </summary>
    public static ObjectResult ToObjectResult(Error error, string? traceId = null)
    {
        var problemDetails = Build(error, error.ValidationErrors, traceId);

        return new ObjectResult(problemDetails)
        {
            StatusCode = problemDetails.Status,
            ContentTypes = { ContentType }
        };
    }

    /// <summary>
    /// Writes a catalogue error directly to the response, for middleware-style handlers.
    /// </summary>
    public static Task WriteAsync(HttpContext httpContext, Error error, CancellationToken cancellationToken = default)
    {
        var problemDetails = Build(error, error.ValidationErrors, ResolveTraceId(httpContext));

        httpContext.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = ContentType;

        return httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
    }

    /// <summary>
    /// Builds a validation failure with a field-to-messages dictionary.
    /// </summary>
    public static ProblemDetails Build(
        Error error,
        IReadOnlyDictionary<string, string[]>? validationErrors,
        string? traceId)
    {
        var statusCode = (int)error.Type;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Type = $"https://httpstatuses.io/{statusCode}",
            Title = error.Message
        };

        problemDetails.Extensions["code"] = error.Code;
        problemDetails.Extensions["traceId"] = traceId ?? Activity.Current?.Id;

        if (validationErrors is { Count: > 0 })
        {
            problemDetails.Extensions["errors"] = validationErrors;
        }

        return problemDetails;
    }

    /// <summary>
    /// Returns the current activity trace id, falling back to the ASP.NET Core request identifier.
    /// </summary>
    public static string ResolveTraceId(HttpContext httpContext) =>
        Activity.Current?.Id ?? httpContext.TraceIdentifier;
}
