using DonationHub.Application.Resources;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Common.Results;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Localization;

namespace DonationHub.Application.Common.Behaviors;

/// <summary>
/// MediatR pipeline behavior executing registered FluentValidation validators before request dispatch.
/// Short-circuits with Validation.Failed and localized field-level errors when input rules fail.
/// </summary>
public class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators,
    IStringLocalizer<SharedMessages>? localizer = null)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
        {
            return await next();
        }

        var context = new ValidationContext<TRequest>(request);
        var failures = new List<FluentValidation.Results.ValidationFailure>();

        // Run sequentially because ValidationContext is not thread-safe.
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(context, cancellationToken);
            failures.AddRange(result.Errors);
        }

        if (failures.Count == 0)
        {
            return await next();
        }

        var errorsDictionary = failures
            .GroupBy(f => f.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => Localize(e.ErrorMessage)).Distinct().ToArray()
            );

        var summaryMessage = localizer is not null
            ? Localize(ValidationErrors.Failed.Code, ValidationErrors.Failed.Message)
            : ValidationErrors.Failed.Message;

        var validationError = Error.Validation(
            ValidationErrors.Failed.Code,
            summaryMessage,
            errorsDictionary);

        return CreateValidationResult(validationError);
    }

    private string Localize(string key, string? fallback = null)
    {
        if (localizer is null)
        {
            return fallback ?? key;
        }

        var localized = localizer[key];
        return localized.ResourceNotFound ? (fallback ?? key) : localized.Value;
    }

    private static TResponse CreateValidationResult(Error error)
    {
        var responseType = typeof(TResponse);

        if (responseType == typeof(Result))
        {
            return (TResponse)(object)Result.Failure(error);
        }

        if (responseType.IsGenericType && responseType.GetGenericTypeDefinition() == typeof(Result<>))
        {
            var valueType = responseType.GetGenericArguments()[0];
            var failureMethod = typeof(Result)
                .GetMethod(nameof(Result.Failure), 1, [typeof(Error)])!
                .MakeGenericMethod(valueType);

            return (TResponse)failureMethod.Invoke(null, [error])!;
        }

        throw new InvalidOperationException($"Type {responseType.FullName} is not a compatible Result type.");
    }
}
