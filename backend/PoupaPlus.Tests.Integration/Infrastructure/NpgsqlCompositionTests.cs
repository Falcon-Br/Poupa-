using Npgsql;
using PoupaPlus.Infrastructure.Persistence;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class NpgsqlCompositionTests(PostgresFixture postgres) : IAsyncLifetime
{
    public Task InitializeAsync() => postgres.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ConnectionFactory_OpensACancellableConnectionWithConfiguredTimeout()
    {
        var factory = CreateFactory(commandTimeoutSeconds: 17);

        await using var connection = await factory.OpenConnectionAsync(CancellationToken.None);
        await using var command = new NpgsqlCommand("SELECT 1;", connection)
        {
            CommandTimeout = factory.CommandTimeoutSeconds
        };

        Assert.Equal(17, command.CommandTimeout);
        Assert.Equal(1, await command.ExecuteScalarAsync(CancellationToken.None));
    }

    [Fact]
    public async Task UnitOfWork_RollsBackAllChangesWhenNotCommitted()
    {
        var unitOfWork = new NpgsqlUnitOfWork(CreateFactory());
        await using var session = (INpgsqlUnitOfWorkSession)await unitOfWork.BeginAsync(CancellationToken.None);
        await using var command = new NpgsqlCommand(
            "INSERT INTO users (id, name, email) VALUES (@id, @name, @email);",
            session.Connection,
            session.Transaction)
        {
            CommandTimeout = session.CommandTimeoutSeconds
        };
        command.Parameters.AddWithValue("id", Guid.NewGuid());
        command.Parameters.AddWithValue("name", "Rollback fixture");
        command.Parameters.AddWithValue("email", "rollback@example.test");
        await command.ExecuteNonQueryAsync(CancellationToken.None);

        await session.RollbackAsync(CancellationToken.None);

        Assert.Equal(0, await postgres.ScalarAsync<long>("SELECT count(*) FROM users;"));
    }

    [Fact]
    public async Task UnitOfWork_CommitsChangesAtomically()
    {
        var unitOfWork = new NpgsqlUnitOfWork(CreateFactory());
        await using var session = (INpgsqlUnitOfWorkSession)await unitOfWork.BeginAsync(CancellationToken.None);
        await using var command = new NpgsqlCommand(
            "INSERT INTO users (id, name, email) VALUES (@id, @name, @email);",
            session.Connection,
            session.Transaction);
        command.Parameters.AddWithValue("id", Guid.NewGuid());
        command.Parameters.AddWithValue("name", "Commit fixture");
        command.Parameters.AddWithValue("email", "commit@example.test");
        await command.ExecuteNonQueryAsync(CancellationToken.None);

        await session.CommitAsync(CancellationToken.None);

        Assert.Equal(1, await postgres.ScalarAsync<long>("SELECT count(*) FROM users;"));
    }

    private NpgsqlConnectionFactory CreateFactory(int commandTimeoutSeconds = 30)
    {
        return new NpgsqlConnectionFactory(new DatabaseOptions
        {
            ConnectionString = postgres.ConnectionString,
            CommandTimeoutSeconds = commandTimeoutSeconds
        });
    }
}
