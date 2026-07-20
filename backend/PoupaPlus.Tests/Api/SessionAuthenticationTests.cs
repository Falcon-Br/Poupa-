using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using PoupaPlus.Api.Authentication;
using PoupaPlus.Api.Controllers.V1;
using PoupaPlus.Application.Authentication;
using PoupaPlus.Domain.Accounts;

namespace PoupaPlus.Tests.Api;

public sealed class SessionAuthenticationTests
{
    [Fact]
    public void Configuration_UsesHardenedCookieAndPersistentDataProtectionKeys()
    {
        var root = Directory.CreateTempSubdirectory("poupa-session-tests-");
        try
        {
            var keysPath = Path.Combine(root.FullName, "keys");
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["DataProtection:KeysPath"] = keysPath
                })
                .Build();
            var services = new ServiceCollection();
            services.AddLogging();
            var options = new AccountSessionOptions { Lifetime = TimeSpan.FromHours(8) };
            services.AddPoupaPlusSessionAuthentication(
                configuration,
                new HostEnvironmentStub(root.FullName),
                options);
            using var provider = services.BuildServiceProvider();

            var cookie = provider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
                .Get(SessionAuthentication.Scheme);
            Assert.Equal("__Host-PoupaPlus.Session", cookie.Cookie.Name);
            Assert.True(cookie.Cookie.HttpOnly);
            Assert.Equal(CookieSecurePolicy.Always, cookie.Cookie.SecurePolicy);
            Assert.Equal(SameSiteMode.Strict, cookie.Cookie.SameSite);
            Assert.Equal("/", cookie.Cookie.Path);
            Assert.True(cookie.SlidingExpiration);
            Assert.Equal(options.Lifetime, cookie.ExpireTimeSpan);

            var protector = provider.GetRequiredService<IDataProtectionProvider>().CreateProtector("session-test");
            Assert.NotEqual("payload", protector.Protect("payload"));
            Assert.NotEmpty(Directory.GetFiles(keysPath, "key-*.xml"));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void AccountMe_ReturnsOnlyTheAuthenticatedPrincipalProfile()
    {
        var account = new Account(
            Guid.NewGuid(),
            "Ana",
            "ana@example.com",
            null,
            new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero));
        var session = new AccountSession(
            Guid.NewGuid(),
            account.Id,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddHours(8));
        var controller = new AccountController
        {
            ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = SessionAuthentication.CreatePrincipal(account, session)
                }
            }
        };

        var response = controller.Me();

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(response.Result);
        var profile = Assert.IsType<AccountResponse>(ok.Value);
        Assert.Equal(account.Id, profile.Id);
        Assert.Equal(account.Email, profile.Email);
        Assert.DoesNotContain(
            profile.GetType().GetProperties(),
            property => property.Name.Contains("Password", StringComparison.OrdinalIgnoreCase));
    }

    private sealed class HostEnvironmentStub(string contentRootPath) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "PoupaPlus.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = contentRootPath;
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = contentRootPath;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
