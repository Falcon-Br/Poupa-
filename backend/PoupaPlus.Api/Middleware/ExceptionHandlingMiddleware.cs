using Microsoft.AspNetCore.Mvc;

namespace PoupaPlus.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request {CorrelationId} was cancelled by the client.", context.TraceIdentifier);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Unhandled request failure. CorrelationId: {CorrelationId}; Path: {Path}",
                context.TraceIdentifier,
                context.Request.Path);

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Unexpected server error",
                Detail = "The request could not be completed. Use the correlation identifier when contacting support.",
                Type = "https://httpstatuses.com/500",
                Instance = context.Request.Path
            };
            problem.Extensions["correlationId"] = context.TraceIdentifier;

            await context.Response.WriteAsJsonAsync(
                problem,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: context.RequestAborted);
        }
    }
}
