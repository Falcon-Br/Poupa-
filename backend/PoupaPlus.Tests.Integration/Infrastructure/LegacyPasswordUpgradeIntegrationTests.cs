using PoupaPlus.Application.Authentication;
using PoupaPlus.Domain.Accounts;
using PoupaPlus.Infrastructure.Persistence;
using PoupaPlus.Infrastructure.Persistence.Repositories;
using PoupaPlus.Infrastructure.Security;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class LegacyPasswordUpgradeIntegrationTests(PostgresFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetAsync();
    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task ValidLegacyLogin_UpgradesHashBeforeReturningSuccess()
    {
        const string email = "legacy-login@example.test";
        const string password = "legacy password";
        var factory = new NpgsqlConnectionFactory(new DatabaseOptions
        {
            ConnectionString = fixture.ConnectionString,
            CommandTimeoutSeconds = 30
        });
        var accounts = new NpgsqlAuthenticationRepository(factory);
        var legacyHash = new LegacySha256PasswordHasher().Hash(password, email);
        var account = await accounts.RegisterAsync(new Account(
            Guid.NewGuid(),
            "Legacy user",
            email,
            legacyHash,
            DateTimeOffset.MinValue));
        var currentHasher = new VersionedPasswordHasher();

        var result = await new LoginAccount(
                accounts,
                new NpgsqlCategoryRepository(factory),
                currentHasher)
            .ExecuteAsync(new LoginAccountCommand(email, password));

        Assert.True(result.IsSuccess);
        var stored = (await accounts.FindByEmailAsync(email))!.PasswordHash!;
        Assert.StartsWith("poupa-pbkdf2-sha256$1$", stored);
        Assert.NotEqual(legacyHash, stored);
        Assert.True(currentHasher.Verify(password, email, stored));
        Assert.False(currentHasher.NeedsRehash(stored));
        Assert.Equal(stored, result.Value.PasswordHash);
    }
}
