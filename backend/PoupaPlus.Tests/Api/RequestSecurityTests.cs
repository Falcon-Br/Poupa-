using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using PoupaPlus.Api.Controllers.V1;
using PoupaPlus.Api.Security;
using PoupaPlus.Application.Authentication;

namespace PoupaPlus.Tests.Api;

public sealed class RequestSecurityTests
{
    [Fact]
    public async Task AuthenticatedMutationWithoutValidTokenIsRejectedBeforeEndpoint()
    {
        var endpointCalled = false;
        var antiforgery = new AntiforgeryStub { Reject = true };
        var middleware = new AuthenticatedAntiforgeryMiddleware(
            _ =>
            {
                endpointCalled = true;
                return Task.CompletedTask;
            },
            antiforgery,
            NullLogger<AuthenticatedAntiforgeryMiddleware>.Instance);
        var context = CreateContext(HttpMethods.Post, authenticated: true);

        await middleware.InvokeAsync(context);

        Assert.True(antiforgery.Validated);
        Assert.False(endpointCalled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        Assert.Contains("ANTIFORGERY_VALIDATION_FAILED", await reader.ReadToEndAsync());
    }

    [Theory]
    [InlineData("GET", true)]
    [InlineData("POST", false)]
    public async Task SafeOrAnonymousRequestSkipsAntiforgery(string method, bool authenticated)
    {
        var endpointCalled = false;
        var antiforgery = new AntiforgeryStub { Reject = true };
        var middleware = new AuthenticatedAntiforgeryMiddleware(
            _ =>
            {
                endpointCalled = true;
                return Task.CompletedTask;
            },
            antiforgery,
            NullLogger<AuthenticatedAntiforgeryMiddleware>.Instance);

        await middleware.InvokeAsync(CreateContext(method, authenticated));

        Assert.False(antiforgery.Validated);
        Assert.True(endpointCalled);
    }

    [Fact]
    public void AbuseSensitiveEndpointsUseDistinctRateLimitPolicies()
    {
        AssertPolicy<AuthenticationController>(nameof(AuthenticationController.Login), ApiRateLimitPolicies.Login);
        AssertPolicy<AuthenticationController>(nameof(AuthenticationController.Register), ApiRateLimitPolicies.Registration);
        AssertPolicy<AuthenticationController>(nameof(AuthenticationController.RequestReset), ApiRateLimitPolicies.Recovery);
        AssertPolicy<AuthenticationController>(nameof(AuthenticationController.ConfirmReset), ApiRateLimitPolicies.Recovery);
        AssertPolicy<SyncController>(nameof(SyncController.Push), ApiRateLimitPolicies.Synchronization);
    }

    [Fact]
    public void RetiredAccountDisclosureSurfaceCannotReturnThroughProgramOrRepository()
    {
        var programPath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "../../../../PoupaPlus.Api/Program.cs"));
        var programSource = File.ReadAllText(programPath);
        var repositoryMethods = typeof(IAuthenticationRepository)
            .GetMethods()
            .Select(method => method.Name)
            .ToArray();

        Assert.DoesNotContain(
            "app.MapPost(\"/api/auth/local\"",
            programSource,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "app.MapGet(\"/api/users\"",
            programSource,
            StringComparison.Ordinal);
        Assert.DoesNotContain("UpsertLocalIdentityAsync", repositoryMethods);
        Assert.DoesNotContain("ListAsync", repositoryMethods);
    }

    [Fact]
    public void ProductionCorsAndAntiforgeryConfigurationAreRestrictive()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cors:AllowedOrigins:0"] = "https://app.poupa.test",
                ["Cors:AllowedOrigins:1"] = "http://insecure.poupa.test"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPoupaPlusRequestSecurity(configuration, new HostEnvironmentStub());
        using var provider = services.BuildServiceProvider();
        var cors = provider.GetRequiredService<IOptions<CorsOptions>>()
            .Value.GetPolicy(ApiRequestSecurityExtensions.CorsPolicy)!;
        var antiforgery = provider.GetRequiredService<IOptions<AntiforgeryOptions>>().Value;

        Assert.Contains("https://app.poupa.test", cors.Origins);
        Assert.DoesNotContain("http://insecure.poupa.test", cors.Origins);
        Assert.True(cors.SupportsCredentials);
        Assert.Equal(ApiRequestSecurityExtensions.AntiforgeryHeader, antiforgery.HeaderName);
        Assert.Equal("__Host-PoupaPlus.Antiforgery", antiforgery.Cookie.Name);
        Assert.Equal(CookieSecurePolicy.Always, antiforgery.Cookie.SecurePolicy);
    }

    private static DefaultHttpContext CreateContext(string method, bool authenticated)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Response.Body = new MemoryStream();
        if (authenticated)
        {
            context.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())],
                "test"));
        }

        return context;
    }

    private static void AssertPolicy<TController>(string methodName, string expectedPolicy)
    {
        var attribute = typeof(TController)
            .GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public)!
            .GetCustomAttribute<EnableRateLimitingAttribute>();
        Assert.NotNull(attribute);
        Assert.Equal(expectedPolicy, attribute.PolicyName);
    }

    private sealed class AntiforgeryStub : IAntiforgery
    {
        public bool Reject { get; init; }
        public bool Validated { get; private set; }

        public AntiforgeryTokenSet GetAndStoreTokens(HttpContext httpContext)
            => new("request-token", "cookie-token", "field", ApiRequestSecurityExtensions.AntiforgeryHeader);

        public AntiforgeryTokenSet GetTokens(HttpContext httpContext) => GetAndStoreTokens(httpContext);
        public Task<bool> IsRequestValidAsync(HttpContext httpContext) => Task.FromResult(!Reject);
        public void SetCookieTokenAndHeader(HttpContext httpContext) { }

        public Task ValidateRequestAsync(HttpContext httpContext)
        {
            Validated = true;
            return Reject
                ? Task.FromException(new AntiforgeryValidationException("invalid antiforgery token"))
                : Task.CompletedTask;
        }

    }
    private sealed class HostEnvironmentStub : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "PoupaPlus.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
