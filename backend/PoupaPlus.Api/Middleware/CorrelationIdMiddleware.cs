namespace PoupaPlus.Api.Middleware;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-ID";
    public const string ItemKey = "CorrelationId";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = TryReadCorrelationId(context.Request.Headers[HeaderName], out var provided)
            ? provided
            : Guid.NewGuid().ToString("D");

        context.Items[ItemKey] = correlationId;
        context.TraceIdentifier = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        await next(context);
    }

    private static bool TryReadCorrelationId(string? value, out string correlationId)
    {
        if (Guid.TryParse(value, out var parsed))
        {
            correlationId = parsed.ToString("D");
            return true;
        }

        correlationId = string.Empty;
        return false;
    }
}
