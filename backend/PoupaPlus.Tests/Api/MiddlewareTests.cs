using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using PoupaPlus.Api.Middleware;

namespace PoupaPlus.Tests.Api;

public sealed class MiddlewareTests
{
    [Fact]
    public async Task CorrelationMiddleware_ReplacesInvalidInputWithASafeIdentifier()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = "unsafe\r\nlog-entry";
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.True(Guid.TryParse(context.TraceIdentifier, out _));
        Assert.Equal(context.TraceIdentifier, context.Items[CorrelationIdMiddleware.ItemKey]);
    }

    [Fact]
    public async Task ExceptionMiddleware_ReturnsSanitizedProblemDetails()
    {
        var context = new DefaultHttpContext();
        context.TraceIdentifier = Guid.NewGuid().ToString("D");
        context.Request.Path = "/api/v1/failing-endpoint";
        context.Response.Body = new MemoryStream();
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new InvalidOperationException("password=poupa_dev; SELECT secret FROM users"),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(context.Response.Body);
        var json = document.RootElement.ToString();

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        Assert.DoesNotContain("poupa_dev", json, StringComparison.Ordinal);
        Assert.DoesNotContain("SELECT secret", json, StringComparison.Ordinal);
        Assert.Equal(
            context.TraceIdentifier,
            document.RootElement.GetProperty("correlationId").GetString());
    }
}
