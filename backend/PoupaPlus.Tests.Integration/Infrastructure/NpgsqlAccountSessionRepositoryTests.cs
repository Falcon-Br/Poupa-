using Npgsql;
using PoupaPlus.Domain.Accounts;
using PoupaPlus.Infrastructure.Persistence;
using PoupaPlus.Infrastructure.Persistence.Repositories;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class NpgsqlAccountSessionRepositoryTests(PostgresFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetAsync();
    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task SessionLifecycle_IsScopedRevocableAndExpiring()
    {
        var userId = Guid.NewGuid();
        await fixture.ExecuteAsync(
            "INSERT INTO users (id, name, email) VALUES (@id, 'Session user', @email)",
            new NpgsqlParameter("id", userId),
            new NpgsqlParameter("email", $"{userId:N}@example.test"));
        var repository = new NpgsqlAccountSessionRepository(new NpgsqlConnectionFactory(new DatabaseOptions
        {
            ConnectionString = fixture.ConnectionString,
            CommandTimeoutSeconds = 30
        }));
        var now = new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);
        var session = new AccountSession(Guid.NewGuid(), userId, now, now.AddHours(8));

        await repository.AddAsync(session);

        Assert.True(await repository.IsActiveAsync(session.Id, userId, now));
        Assert.False(await repository.IsActiveAsync(session.Id, Guid.NewGuid(), now));
        Assert.False(await repository.IsActiveAsync(session.Id, userId, session.ExpiresAt));

        await repository.RevokeAsync(session.Id, userId, now.AddMinutes(1));

        Assert.False(await repository.IsActiveAsync(session.Id, userId, now.AddMinutes(2)));
        Assert.Equal(1, await fixture.ScalarAsync<int>(
            "SELECT count(*) FROM account_sessions WHERE user_id = @userId AND revoked_at IS NOT NULL",
            new NpgsqlParameter("userId", userId)));
    }
}
