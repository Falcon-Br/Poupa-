using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PoupaPlus.Api.Authentication;
using PoupaPlus.Api.Controllers.V1;
using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Authentication;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Accounts;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Tests.Api;

public sealed class AuthenticationControllerSessionTests
{
    [Fact]
    public async Task LoginCreatesServerSession_AndLogoutRevokesIt()
    {
        var account = new Account(
            Guid.NewGuid(),
            "Ana",
            "ana@example.com",
            "stored-hash",
            new DateTimeOffset(2026, 7, 15, 10, 0, 0, TimeSpan.Zero));
        var accounts = new AuthenticationRepositoryStub(account);
        var sessions = new SessionRepositoryStub();
        var clock = new ClockStub();
        var authentication = new AuthenticationServiceStub();
        var services = new ServiceCollection()
            .AddSingleton<IAuthenticationService>(authentication)
            .BuildServiceProvider();
        var httpContext = new DefaultHttpContext { RequestServices = services };
        var controller = CreateController(account, accounts, sessions, clock, httpContext);

        var login = await controller.Login(new global::LoginAccountRequest(account.Email, "valid"), CancellationToken.None);

        Assert.IsType<OkObjectResult>(login.Result);
        Assert.Equal(SessionAuthentication.Scheme, authentication.SignInScheme);
        Assert.NotNull(authentication.Principal);
        Assert.True(SessionAuthentication.TryGetIdentity(authentication.Principal, out var userId, out var sessionId));
        Assert.Equal(account.Id, userId);
        Assert.True(await sessions.IsActiveAsync(sessionId, account.Id, clock.UtcNow));
        Assert.True(authentication.Properties?.IsPersistent);
        Assert.Equal(clock.UtcNow.AddHours(8), authentication.Properties?.ExpiresUtc);

        httpContext.User = authentication.Principal;
        var logout = await controller.Logout(CancellationToken.None);

        Assert.IsType<NoContentResult>(logout);
        Assert.True(authentication.SignedOut);
        Assert.False(await sessions.IsActiveAsync(sessionId, account.Id, clock.UtcNow));
    }

    [Fact]
    public async Task PasswordResetRequestDoesNotRevealWhetherAccountExists()
    {
        var account = new Account(Guid.NewGuid(), "Ana", "ana@example.com", "hash", DateTimeOffset.UtcNow);
        var accounts = new AuthenticationRepositoryStub(account);
        var sessions = new SessionRepositoryStub();
        var clock = new ClockStub();
        var controller = CreateController(account, accounts, sessions, clock, new DefaultHttpContext());

        var existing = await controller.RequestReset(
            new global::PasswordResetRequest(account.Email), CancellationToken.None);
        var unknown = await controller.RequestReset(
            new global::PasswordResetRequest("unknown@example.com"), CancellationToken.None);

        var existingOk = Assert.IsType<OkObjectResult>(existing.Result);
        var unknownOk = Assert.IsType<OkObjectResult>(unknown.Result);
        Assert.IsType<global::PasswordResetResponse>(existingOk.Value);
        Assert.Equal(existingOk.Value, unknownOk.Value);
    }

    private static AuthenticationController CreateController(
        Account account,
        IAuthenticationRepository accounts,
        IAccountSessionRepository sessions,
        IClock clock,
        HttpContext httpContext)
    {
        var categories = new CategoryRepositoryStub();
        var passwordHasher = new PasswordHasherStub();
        var controller = new AuthenticationController(
            new RegisterAccount(accounts, categories, passwordHasher),
            new LoginAccount(accounts, categories, passwordHasher),
            new StartAccountSession(sessions, clock, new AccountSessionOptions { Lifetime = TimeSpan.FromHours(8) }),
            new EndAccountSession(sessions, clock),
            new RequestPasswordReset(accounts, new RecoveryTokenHasherStub(), new TokenGeneratorStub(), clock),
            new ConfirmPasswordReset(accounts, passwordHasher, new RecoveryTokenHasherStub()),
            new global::PasswordResetEmailSender(new ConfigurationBuilder().Build()),
            NullLogger<AuthenticationController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
        return controller;
    }

    private sealed class AuthenticationServiceStub : IAuthenticationService
    {
        public string? SignInScheme { get; private set; }
        public ClaimsPrincipal? Principal { get; private set; }
        public AuthenticationProperties? Properties { get; private set; }
        public bool SignedOut { get; private set; }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme)
            => Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
            => Task.CompletedTask;

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
            => Task.CompletedTask;

        public Task SignInAsync(
            HttpContext context,
            string? scheme,
            ClaimsPrincipal principal,
            AuthenticationProperties? properties)
        {
            SignInScheme = scheme;
            Principal = principal;
            Properties = properties;
            return Task.CompletedTask;
        }

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            SignedOut = true;
            return Task.CompletedTask;
        }
    }

    private sealed class ClockStub : IClock
    {
        public DateTimeOffset UtcNow => new(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);
    }

    private sealed class PasswordHasherStub : IPasswordHasher
    {
        public string Hash(string password, string normalizedEmail) => "stored-hash";
        public bool Verify(string password, string normalizedEmail, string passwordHash) => password == "valid";
        public bool NeedsRehash(string passwordHash) => false;
    }

    private sealed class TokenGeneratorStub : IRecoveryTokenGenerator
    {
        public string Generate() => "token";
    }

    private sealed class RecoveryTokenHasherStub : IRecoveryTokenHasher
    {
        public string Hash(string token) => "token-hash";
    }

    private sealed class AuthenticationRepositoryStub(Account account) : IAuthenticationRepository
    {
        public Task<Account> UpsertLocalIdentityAsync(Guid? requestedId, string name, string normalizedEmail, CancellationToken cancellationToken = default)
            => Task.FromResult(account);
        public Task<Account?> RegisterAsync(Account value, CancellationToken cancellationToken = default)
            => Task.FromResult<Account?>(value);
        public Task<Account?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
            => Task.FromResult<Account?>(normalizedEmail == account.Email ? account : null);
        public Task<bool> UpgradePasswordHashAsync(Guid userId, string currentPasswordHash, string newPasswordHash, CancellationToken cancellationToken = default)
            => Task.FromResult(true);
        public Task<IReadOnlyCollection<Account>> ListAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<Account>>([account]);
        public Task SavePasswordResetTokenAsync(Guid userId, string tokenHash, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
        public Task<bool> ConsumePasswordResetAsync(string normalizedEmail, string tokenHash, string newPasswordHash, CancellationToken cancellationToken = default)
            => Task.FromResult(true);
    }

    private sealed class SessionRepositoryStub : IAccountSessionRepository
    {
        private readonly Dictionary<Guid, AccountSession> sessions = [];

        public Task AddAsync(AccountSession session, CancellationToken cancellationToken = default)
        {
            sessions.Add(session.Id, session);
            return Task.CompletedTask;
        }

        public Task<bool> IsActiveAsync(Guid sessionId, Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default)
            => Task.FromResult(
                sessions.TryGetValue(sessionId, out var session) &&
                session.UserId == userId &&
                session.IsActive(now));

        public Task RevokeAsync(Guid sessionId, Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken = default)
        {
            if (sessions.TryGetValue(sessionId, out var session) && session.UserId == userId)
            {
                sessions[sessionId] = session with { RevokedAt = revokedAt };
            }

            return Task.CompletedTask;
        }

        public Task RevokeAllAsync(Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class CategoryRepositoryStub : ICategoryRepository
    {
        public Task<IReadOnlyCollection<Category>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<Category>>([]);
        public Task<Category?> FindAsync(Guid userId, Guid categoryId, CancellationToken cancellationToken = default)
            => Task.FromResult<Category?>(null);
        public Task UpsertAsync(Guid userId, Category category, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
        public Task<bool> DeleteAsync(Guid userId, Guid categoryId, CancellationToken cancellationToken = default)
            => Task.FromResult(false);
    }
}
