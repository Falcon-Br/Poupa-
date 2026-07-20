using PoupaPlus.Application.Common;

namespace PoupaPlus.Api.Validation;

public sealed class ValidationEndpointFilter<T>(IValidator<T> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var command = context.Arguments.OfType<T>().FirstOrDefault();
        if (command is null)
        {
            return await next(context);
        }

        var validation = validator.Validate(command);
        if (validation.IsValid)
        {
            return await next(context);
        }

        var errors = validation.Failures
            .GroupBy(failure => failure.Field)
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.Message).ToArray());

        return Results.ValidationProblem(
            errors,
            title: "Request validation failed",
            statusCode: StatusCodes.Status400BadRequest);
    }
}
