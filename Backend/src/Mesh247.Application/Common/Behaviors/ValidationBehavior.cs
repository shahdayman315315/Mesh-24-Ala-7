using System.Reflection;
using FluentValidation;
using MediatR;
using Mesh247.Application.Common.Models;

namespace Mesh247.Application.Common.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_validators.Any())
        {
            return await next();
        }

        var context = new ValidationContext<TRequest>(request);
        var validationResults = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var failures = validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count == 0)
        {
            return await next();
        }

        var errorDictionary = failures
            .GroupBy(f => f.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        if (typeof(TResponse) == typeof(Result))
        {
            return (TResponse)(object)Result.ValidationFailure(errorDictionary);
        }

        if (typeof(TResponse).IsGenericType &&
            typeof(TResponse).GetGenericTypeDefinition() == typeof(Result<>))
        {
            var method = typeof(TResponse).GetMethod(
                nameof(Result<object>.ValidationFailure),
                BindingFlags.Public | BindingFlags.Static,
                [typeof(IDictionary<string, string[]>)]);

            if (method is not null)
            {
                return (TResponse)method.Invoke(null, [errorDictionary])!;
            }
        }

        throw new ValidationException(failures);
    }
}
