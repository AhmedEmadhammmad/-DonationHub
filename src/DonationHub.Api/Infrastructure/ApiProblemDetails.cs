using System.Diagnostics;
using DonationHub.Application.Resources;
using DonationHub.Domain.Common.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace DonationHub.Api.Infrastructure;

/// <summary>
/// Single place that builds RFC 9457 ProblemDetails payloads with the DonationHub
/// <c>code</c>, <c>traceId</c> and optional field-level <c>errors</c> extensions.
/// Translates error messages at the API edge using <see cref="IStringLocalizer{SharedMessages}"/>.
/// </summary>
public static class ApiProblemDetails
{
    /// <summary>Media type required by RFC 9457.</summary>
    public const string ContentType = "application/problem+json";

    /// <summary>
    /// Builds an <see cref="ObjectResult"/> for a catalogue error, localizing its message when a localizer is available.
    /// </summary>
    public static ObjectResult ToObjectResult(Error error, HttpContext httpContext)
    {
        var localizer = httpContext.RequestServices.GetService<IStringLocalizer<SharedMessages>>();
        var problemDetails = Build(error, error.ValidationErrors, ResolveTraceId(httpContext), localizer);

        return new ObjectResult(problemDetails)
        {
            StatusCode = problemDetails.Status,
            ContentTypes = { ContentType }
        };
    }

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
        var localizer = httpContext.RequestServices.GetService<IStringLocalizer<SharedMessages>>();
        var problemDetails = Build(error, error.ValidationErrors, ResolveTraceId(httpContext), localizer);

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
        string? traceId,
        IStringLocalizer<SharedMessages>? localizer = null)
    {
        var statusCode = (int)error.Type;
        var title = error.Message;

        if (localizer is not null)
        {
            var localized = localizer[error.Code];
            if (!localized.ResourceNotFound)
            {
                title = localized.Value;
            }
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Type = $"https://httpstatuses.io/{statusCode}",
            Title = title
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
