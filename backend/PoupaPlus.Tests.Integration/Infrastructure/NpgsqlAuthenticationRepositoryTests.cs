using PoupaPlus.Domain.Accounts;
using PoupaPlus.Infrastructure.Persistence;
using PoupaPlus.Infrastructure.Persistence.Repositories;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class NpgsqlAuthenticationRepositoryTests(PostgresFixture database) : IAsyncLifetime
{
    public Task InitializeAsync() => database.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task RegistrationDoesNotOverwriteAnExistingPasswordAccount()
    {
        var repository = CreateRepository();
        var account = new Account(
            Guid.NewGuid(),
            "Ana",
            "ana@example.com",
            "current-hash",
            DateTimeOffset.MinValue);

        var registered = await repository.RegisterAsync(account);
        var duplicate = await repository.RegisterAsync(account with { PasswordHash = "another-hash" });

        Assert.NotNull(registered);
        Assert.Equal("current-hash", registered.PasswordHash);
        Assert.Null(duplicate);
        Assert.Equal("current-hash", (await repository.FindByEmailAsync("ana@example.com"))!.PasswordHash);
    }

    [Fact]
    public async Task PasswordReset_IsTransactionalAndSingleUse()
    {
        var repository = CreateRepository();
        var account = await repository.RegisterAsync(new Account(
            Guid.NewGuid(),
            "Ana",
            "ana@example.com",
            "old-hash",
            DateTimeOffset.MinValue));
        var sessionRepository = CreateSessionRepository();
        var session = new AccountSession(
            Guid.NewGuid(),
            account!.Id,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddHours(8));
        await sessionRepository.AddAsync(session);
        await repository.SavePasswordResetTokenAsync(
            account!.Id,
            "old-token-hash",
            DateTimeOffset.UtcNow.AddMinutes(30));
        await repository.SavePasswordResetTokenAsync(
            account.Id,
            "current-token-hash",
            DateTimeOffset.UtcNow.AddMinutes(30));

        var invalidatedPrevious = await repository.ConsumePasswordResetAsync(
            "ana@example.com",
            "old-token-hash",
            "should-not-be-used");
        var first = await repository.ConsumePasswordResetAsync(
            "ana@example.com",
            "current-token-hash",
            "new-hash");
        var retry = await repository.ConsumePasswordResetAsync(
            "ana@example.com",
            "current-token-hash",
            "other-hash");

        Assert.True(first);
        Assert.False(invalidatedPrevious);
        Assert.False(retry);
        Assert.Equal("new-hash", (await repository.FindByEmailAsync("ana@example.com"))!.PasswordHash);
        Assert.False(await sessionRepository.IsActiveAsync(
            session.Id,
            account.Id,
            DateTimeOffset.UtcNow));
        Assert.Equal(2, await database.ScalarAsync<long>(
            "SELECT count(*) FROM password_reset_tokens WHERE user_id = @userId AND used_at IS NOT NULL",
            new Npgsql.NpgsqlParameter("userId", account.Id)));
    }

    [Fact]
    public async Task PasswordReset_RejectsExpiredTokenWithoutChangingPassword()
    {
        var repository = CreateRepository();
        var account = await repository.RegisterAsync(new Account(Guid.NewGuid(), "Ana", "ana@example.com", "old-hash", DateTimeOffset.MinValue));
        await repository.SavePasswordResetTokenAsync(
            account!.Id,
            "expired-token-hash",
            DateTimeOffset.UtcNow.AddMinutes(-1));

        var changed = await repository.ConsumePasswordResetAsync(
            "ana@example.com",
            "expired-token-hash",
            "new-hash");

        Assert.False(changed);
        Assert.Equal("old-hash", (await repository.FindByEmailAsync("ana@example.com"))!.PasswordHash);
    }

    private NpgsqlAuthenticationRepository CreateRepository()
        => new(new NpgsqlConnectionFactory(new DatabaseOptions
        {
            ConnectionString = database.ConnectionString,
            CommandTimeoutSeconds = 10
        }));

    private NpgsqlAccountSessionRepository CreateSessionRepository()
        => new(new NpgsqlConnectionFactory(new DatabaseOptions
        {
            ConnectionString = database.ConnectionString,
            CommandTimeoutSeconds = 10
        }));
}
