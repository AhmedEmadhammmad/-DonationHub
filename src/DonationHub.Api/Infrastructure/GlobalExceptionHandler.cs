using System.Diagnostics;
using DonationHub.Application.Resources;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace DonationHub.Api.Infrastructure;

/// <summary>
/// Centralized ASP.NET Core exception handler capturing unhandled errors,
/// logging with full trace details, and returning sanitized RFC 9457 ProblemDetails.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const string UnhandledCode = "Server.UnhandledException";
    private const string DefaultUnhandledMessage = "An unexpected error occurred while processing your request.";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation(
                "Request {Method} {Path} was cancelled by the client.",
                httpContext.Request.Method,
                httpContext.Request.Path);
            httpContext.Response.StatusCode = 499;
            return true;
        }

        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        logger.LogError(
            exception,
            "Unhandled exception caught during request execution on {Path}. TraceId: {TraceId}",
            httpContext.Request.Path,
            traceId);

        var localizer = httpContext.RequestServices.GetService<IStringLocalizer<SharedMessages>>();
        var localizedTitle = localizer?[UnhandledCode];
        var title = localizedTitle is { ResourceNotFound: false }
            ? localizedTitle.Value
            : DefaultUnhandledMessage;

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Type = "https://httpstatuses.io/500",
            Title = title,
            Detail = null // Never leak database details, SQL statements, or stack traces
        };

        problemDetails.Extensions["code"] = UnhandledCode;
        problemDetails.Extensions["traceId"] = traceId;

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/problem+json";

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}
