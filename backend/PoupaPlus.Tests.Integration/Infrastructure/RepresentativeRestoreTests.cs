namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class RepresentativeRestoreTests(PostgresFixture postgres) : IAsyncLifetime
{
    public Task InitializeAsync() => postgres.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task SyntheticSnapshot_RestoresExpectedCountsSumsAndUserIsolation()
    {
        var fixturePath = Path.Combine(
            AppContext.BaseDirectory,
            "database",
            "fixtures",
            "stabilization-snapshot.sql");
        var fixture = await File.ReadAllTextAsync(fixturePath);

        await postgres.ExecuteAsync(fixture);

        Assert.Equal(2, await postgres.ScalarAsync<long>("SELECT count(*) FROM users;"));
        Assert.Equal(3, await postgres.ScalarAsync<long>("SELECT count(*) FROM categories;"));
        Assert.Equal(4, await postgres.ScalarAsync<long>("SELECT count(*) FROM transactions;"));
        Assert.Equal(9725.50m, await postgres.ScalarAsync<decimal>("SELECT sum(amount) FROM transactions;"));
        Assert.Equal(
            3,
            await postgres.ScalarAsync<long>(
                "SELECT count(*) FROM transactions WHERE user_id = '10000000-0000-0000-0000-000000000001';"));
        Assert.Equal(
            1,
            await postgres.ScalarAsync<long>(
                "SELECT count(*) FROM transactions WHERE user_id = '10000000-0000-0000-0000-000000000002';"));
        Assert.Equal(2, await postgres.ScalarAsync<long>("SELECT count(*) FROM sync_queue;"));
    }
}
