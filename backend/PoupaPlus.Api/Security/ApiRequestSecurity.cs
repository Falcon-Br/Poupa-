using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace PoupaPlus.Api.Security;

public static class ApiRateLimitPolicies
{
    public const string Login = "login";
    public const string Registration = "registration";
    public const string Recovery = "recovery";
    public const string Synchronization = "synchronization";
}

public static class ApiRequestSecurityExtensions
{
    public const string CorsPolicy = "frontend";
    public const string AntiforgeryHeader = "X-CSRF-TOKEN";

    public static IServiceCollection AddPoupaPlusRequestSecurity(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddAntiforgery(options =>
        {
            options.HeaderName = AntiforgeryHeader;
            options.Cookie.Name = "__Host-PoupaPlus.Antiforgery";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Path = "/";
            options.Cookie.IsEssential = true;
        });

        var configuredOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        var allowedOrigins = configuredOrigins
            .Concat(environment.IsDevelopment()
                ? ["http://127.0.0.1:5173", "http://localhost:5173"]
                : [])
            .Where(origin => Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
                             (uri.Scheme == Uri.UriSchemeHttps || environment.IsDevelopment()))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        services.AddCors(options => options.AddPolicy(CorsPolicy, policy =>
        {
            if (allowedOrigins.Length > 0)
            {
                policy.WithOrigins(allowedOrigins);
            }

            policy
                .WithHeaders("Content-Type", AntiforgeryHeader, "X-Correlation-ID")
                .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
                .AllowCredentials();
        }));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = WriteRateLimitProblemAsync;
            AddFixedWindowPolicy(options, configuration, ApiRateLimitPolicies.Login, 10, TimeSpan.FromMinutes(1));
            AddFixedWindowPolicy(options, configuration, ApiRateLimitPolicies.Registration, 5, TimeSpan.FromHours(1));
            AddFixedWindowPolicy(options, configuration, ApiRateLimitPolicies.Recovery, 5, TimeSpan.FromMinutes(15));
            AddFixedWindowPolicy(options, configuration, ApiRateLimitPolicies.Synchronization, 60, TimeSpan.FromMinutes(1));
        });

        return services;
    }

    private static void AddFixedWindowPolicy(
        RateLimiterOptions options,
        IConfiguration configuration,
        string policyName,
        int defaultPermitLimit,
        TimeSpan defaultWindow)
    {
        var section = configuration.GetSection($"Security:RateLimits:{policyName}");
        var permitLimit = Math.Clamp(section.GetValue<int?>("PermitLimit") ?? defaultPermitLimit, 1, 10_000);
        var windowSeconds = Math.Clamp(
            section.GetValue<int?>("WindowSeconds") ?? (int)defaultWindow.TotalSeconds,
            1,
            86_400);

        options.AddPolicy(policyName, context => RateLimitPartition.GetFixedWindowLimiter(
            GetClientKey(context),
            _ => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = permitLimit,
                QueueLimit = 0,
                Window = TimeSpan.FromSeconds(windowSeconds)
            }));
    }

    private static string GetClientKey(HttpContext context)
        => context.Connection.RemoteIpAddress is { } address
            ? address.MapToIPv6().ToString()
            : IPAddress.IPv6None.ToString();

    private static async ValueTask WriteRateLimitProblemAsync(
        OnRejectedContext context,
        CancellationToken cancellationToken)
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds)
                .ToString(CultureInfo.InvariantCulture);
        }

        context.HttpContext.Response.ContentType = "application/problem+json";
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too many requests",
            Detail = "Limite de tentativas excedido. Aguarde antes de tentar novamente.",
            Type = "https://httpstatuses.com/429"
        };
        problem.Extensions["code"] = "RATE_LIMIT_EXCEEDED";
        await JsonSerializer.SerializeAsync(
            context.HttpContext.Response.Body,
            problem,
            cancellationToken: cancellationToken);
    }
}

public sealed class AuthenticatedAntiforgeryMiddleware(
    RequestDelegate next,
    IAntiforgery antiforgery,
    ILogger<AuthenticatedAntiforgeryMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true && IsStateChanging(context.Request.Method))
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException exception)
            {
                logger.LogWarning(
                    "Antiforgery validation rejected {Method} {Path}.",
                    context.Request.Method,
                    context.Request.Path);
                await WriteFailureAsync(context, exception);
                return;
            }
        }

        await next(context);
    }

    private static bool IsStateChanging(string method)
        => !HttpMethods.IsGet(method) &&
           !HttpMethods.IsHead(method) &&
           !HttpMethods.IsOptions(method) &&
           !HttpMethods.IsTrace(method);

    private static Task WriteFailureAsync(HttpContext context, AntiforgeryValidationException exception)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        context.Response.ContentType = "application/problem+json";
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Antiforgery validation failed",
            Detail = "A requisição não contém uma prova antiforgery válida.",
            Type = "https://httpstatuses.com/400"
        };
        problem.Extensions["code"] = "ANTIFORGERY_VALIDATION_FAILED";
        return JsonSerializer.SerializeAsync(
            context.Response.Body,
            problem,
            cancellationToken: context.RequestAborted);
    }
}
