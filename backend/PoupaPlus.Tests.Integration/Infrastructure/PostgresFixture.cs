using Npgsql;
using PoupaPlus.Infrastructure.Persistence.Migrations;
using Testcontainers.PostgreSql;

namespace PoupaPlus.Tests.Integration.Infrastructure;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("poupa_plus_tests")
        .WithUsername("poupa_tests")
        .WithPassword("poupa_tests_password")
        .Build();

    public string ConnectionString => _container.GetConnectionString();
    public MigrationRunResult? InitialMigrationResult { get; private set; }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        var runner = new SqlMigrationRunner(
            new MigrationDatabaseOptions
            {
                ConnectionString = ConnectionString,
                CommandTimeoutSeconds = 30
            },
            new EmbeddedMigrationCatalog());
        InitialMigrationResult = await runner.ApplyAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    public async Task ResetAsync()
    {
        const string sql = """
            TRUNCATE TABLE
                sync_queue,
                password_reset_tokens,
                predictable_incomes,
                goals,
                transactions,
                categories,
                household_members,
                households,
                users
            RESTART IDENTITY CASCADE;
            """;

        await ExecuteAsync(sql);
    }

    public async Task ExecuteAsync(string sql, params NpgsqlParameter[] parameters)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<T> ScalarAsync<T>(string sql, params NpgsqlParameter[] parameters)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        var result = await command.ExecuteScalarAsync();
        return (T)Convert.ChangeType(result!, typeof(T));
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}
