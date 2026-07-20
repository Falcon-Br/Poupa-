using Npgsql;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class CurrentSchemaTests(PostgresFixture postgres) : IAsyncLifetime
{
    public Task InitializeAsync() => postgres.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CurrentSchema_CanBeAppliedAndStoresFixturesForDistinctUsers()
    {
        var firstUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var secondUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        const string insertUser = """
            INSERT INTO users (id, name, email)
            VALUES (@id, @name, @email);
            """;

        await postgres.ExecuteAsync(
            insertUser,
            new NpgsqlParameter("id", firstUserId),
            new NpgsqlParameter("name", "First fixture"),
            new NpgsqlParameter("email", "first@example.test"));
        await postgres.ExecuteAsync(
            insertUser,
            new NpgsqlParameter("id", secondUserId),
            new NpgsqlParameter("name", "Second fixture"),
            new NpgsqlParameter("email", "second@example.test"));

        var firstCount = await postgres.ScalarAsync<long>(
            "SELECT count(*) FROM users WHERE id = @userId;",
            new NpgsqlParameter("userId", firstUserId));
        var secondCount = await postgres.ScalarAsync<long>(
            "SELECT count(*) FROM users WHERE id = @userId;",
            new NpgsqlParameter("userId", secondUserId));

        Assert.Equal(1, firstCount);
        Assert.Equal(1, secondCount);
    }

    [Fact]
    public async Task ResetAsync_RemovesFixtureDataDeterministically()
    {
        await postgres.ExecuteAsync(
            "INSERT INTO users (id, name, email) VALUES (@id, @name, @email);",
            new NpgsqlParameter("id", Guid.NewGuid()),
            new NpgsqlParameter("name", "Disposable fixture"),
            new NpgsqlParameter("email", "disposable@example.test"));

        await postgres.ResetAsync();

        Assert.Equal(0, await postgres.ScalarAsync<long>("SELECT count(*) FROM users;"));
    }
}
