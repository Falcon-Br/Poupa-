using PoupaPlus.Application.Abstractions;
using PoupaPlus.Domain.Accounts;

namespace PoupaPlus.Application.Authentication;

public sealed class AccountSessionOptions
{
    public TimeSpan Lifetime { get; init; } = TimeSpan.FromHours(8);

    public void Validate()
    {
        if (Lifetime <= TimeSpan.Zero || Lifetime > TimeSpan.FromDays(30))
        {
            throw new InvalidOperationException("Account session lifetime must be between zero and 30 days.");
        }
    }
}

public interface IAccountSessionRepository
{
    Task AddAsync(AccountSession session, CancellationToken cancellationToken = default);
    Task<bool> IsActiveAsync(
        Guid sessionId,
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);
    Task RevokeAsync(
        Guid sessionId,
        Guid userId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken = default);
    Task RevokeAllAsync(
        Guid userId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken = default);
}

public sealed class StartAccountSession(
    IAccountSessionRepository sessionRepository,
    IClock clock,
    AccountSessionOptions options)
{
    public async Task<AccountSession> ExecuteAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var session = new AccountSession(
            Guid.NewGuid(),
            userId,
            clock.UtcNow,
            clock.UtcNow.Add(options.Lifetime));
        await sessionRepository.AddAsync(session, cancellationToken);
        return session;
    }
}

public sealed class ValidateAccountSession(
    IAccountSessionRepository sessionRepository,
    IClock clock)
{
    public Task<bool> ExecuteAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
        => sessionRepository.IsActiveAsync(sessionId, userId, clock.UtcNow, cancellationToken);
}

public sealed class EndAccountSession(
    IAccountSessionRepository sessionRepository,
    IClock clock)
{
    public Task ExecuteAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
        => sessionRepository.RevokeAsync(sessionId, userId, clock.UtcNow, cancellationToken);
}

public sealed class EndAllAccountSessions(
    IAccountSessionRepository sessionRepository,
    IClock clock)
{
    public Task ExecuteAsync(Guid userId, CancellationToken cancellationToken = default)
        => sessionRepository.RevokeAllAsync(userId, clock.UtcNow, cancellationToken);
}
