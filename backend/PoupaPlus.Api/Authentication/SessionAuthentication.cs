using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using PoupaPlus.Application.Authentication;
using PoupaPlus.Domain.Accounts;

namespace PoupaPlus.Api.Authentication;

public static class SessionAuthentication
{
    public const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;
    public const string SessionIdClaim = "poupa:session_id";
    public const string CreatedAtClaim = "poupa:created_at";

    public static ClaimsPrincipal CreatePrincipal(Account account, AccountSession session)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new Claim(ClaimTypes.Name, account.Name),
            new Claim(ClaimTypes.Email, account.Email),
            new Claim(SessionIdClaim, session.Id.ToString()),
            new Claim(CreatedAtClaim, account.CreatedAt.ToString("O"))
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme));
    }

    public static bool TryGetIdentity(ClaimsPrincipal principal, out Guid userId, out Guid sessionId)
    {
        userId = default;
        sessionId = default;
        return Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out userId) &&
               Guid.TryParse(principal.FindFirstValue(SessionIdClaim), out sessionId);
    }
}

public static class SessionAuthenticationExtensions
{
    public static IServiceCollection AddPoupaPlusSessionAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment,
        AccountSessionOptions sessionOptions)
    {
        var configuredPath = configuration["DataProtection:KeysPath"];
        var keysPath = Path.GetFullPath(
            string.IsNullOrWhiteSpace(configuredPath)
                ? Path.Combine(environment.ContentRootPath, ".data-protection-keys")
                : configuredPath,
            environment.ContentRootPath);
        Directory.CreateDirectory(keysPath);

        services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(keysPath))
            .SetApplicationName("PoupaPlus");
        services.AddScoped<AccountSessionCookieEvents>();
        services
            .AddAuthentication(SessionAuthentication.Scheme)
            .AddCookie(SessionAuthentication.Scheme, options =>
            {
                options.Cookie.Name = "__Host-PoupaPlus.Session";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.Path = "/";
                options.Cookie.IsEssential = true;
                options.ExpireTimeSpan = sessionOptions.Lifetime;
                options.SlidingExpiration = true;
                options.EventsType = typeof(AccountSessionCookieEvents);
            });
        services.AddAuthorization();
        return services;
    }
}

public sealed class AccountSessionCookieEvents(ValidateAccountSession validateSession)
    : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        if (!SessionAuthentication.TryGetIdentity(context.Principal!, out var userId, out var sessionId) ||
            !await validateSession.ExecuteAsync(sessionId, userId, context.HttpContext.RequestAborted))
        {
            context.RejectPrincipal();
        }
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
        => WriteProblemAsync(context.Response, StatusCodes.Status401Unauthorized, "AUTHENTICATION_REQUIRED");

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
        => WriteProblemAsync(context.Response, StatusCodes.Status403Forbidden, "ACCESS_DENIED");

    private static Task WriteProblemAsync(HttpResponse response, int status, string code)
    {
        response.StatusCode = status;
        response.ContentType = "application/problem+json";
        var problem = new ProblemDetails
        {
            Status = status,
            Title = status == StatusCodes.Status401Unauthorized
                ? "Authentication required"
                : "Access denied",
            Type = $"https://httpstatuses.com/{status}"
        };
        problem.Extensions["code"] = code;
        return JsonSerializer.SerializeAsync(
            response.Body,
            problem,
            cancellationToken: response.HttpContext.RequestAborted);
    }
}
