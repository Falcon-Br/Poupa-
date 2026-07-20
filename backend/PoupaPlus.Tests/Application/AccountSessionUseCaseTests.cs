using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Authentication;
using PoupaPlus.Domain.Accounts;

namespace PoupaPlus.Tests.Application;

public sealed class AccountSessionUseCaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task StartValidateAndEnd_UseServerControlledSessionState()
    {
        var repository = new SessionRepositoryStub();
        var clock = new ClockStub();
        var options = new AccountSessionOptions { Lifetime = TimeSpan.FromHours(8) };
        var userId = Guid.NewGuid();

        var session = await new StartAccountSession(repository, clock, options).ExecuteAsync(userId);

        Assert.Equal(userId, session.UserId);
        Assert.Equal(Now, session.CreatedAt);
        Assert.Equal(Now.AddHours(8), session.ExpiresAt);
        Assert.True(await new ValidateAccountSession(repository, clock).ExecuteAsync(session.Id, userId));

        await new EndAccountSession(repository, clock).ExecuteAsync(session.Id, userId);

        Assert.False(await new ValidateAccountSession(repository, clock).ExecuteAsync(session.Id, userId));
    }

    [Fact]
    public void Options_RejectUnboundedSessionLifetime()
    {
        var options = new AccountSessionOptions { Lifetime = TimeSpan.FromDays(31) };

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    private sealed class ClockStub : IClock
    {
        public DateTimeOffset UtcNow => Now;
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
        {
            foreach (var session in sessions.Values.Where(item => item.UserId == userId).ToArray())
            {
                sessions[session.Id] = session with { RevokedAt = revokedAt };
            }

            return Task.CompletedTask;
        }
    }
}
