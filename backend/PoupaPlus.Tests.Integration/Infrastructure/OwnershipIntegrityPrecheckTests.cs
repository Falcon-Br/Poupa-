using Npgsql;
using PoupaPlus.Infrastructure.Persistence.Migrations;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class OwnershipIntegrityPrecheckTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Migration_FailsAtomicallyWhenExistingOwnershipIsInvalid()
    {
        var schema = $"ownership_{Guid.NewGuid():N}";
        await fixture.ExecuteAsync($"CREATE SCHEMA {schema}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            SearchPath = schema
        }.ConnectionString;
        var runner = new SqlMigrationRunner(
            new MigrationDatabaseOptions
            {
                ConnectionString = connectionString,
                CommandTimeoutSeconds = 30
            },
            new EmbeddedMigrationCatalog());

        try
        {
            await runner.ApplyThroughAsync("003");
            var firstUserId = Guid.NewGuid();
            var secondUserId = Guid.NewGuid();
            var categoryId = Guid.NewGuid();
            await ExecuteAsync(
                connectionString,
                """
                INSERT INTO users (id, name, email)
                VALUES
                    (@firstUserId, 'First', 'precheck-first@example.test'),
                    (@secondUserId, 'Second', 'precheck-second@example.test');
                INSERT INTO categories (id, user_id, name, color)
                VALUES (@categoryId, @firstUserId, 'Foreign category', '#176b5b');
                INSERT INTO transactions (id, user_id, kind, description, amount, category_id, occurred_at)
                VALUES (@transactionId, @secondUserId, 'variable_expense', 'Invalid owner', 10, @categoryId, DATE '2026-07-15');
                """,
                new NpgsqlParameter("firstUserId", firstUserId),
                new NpgsqlParameter("secondUserId", secondUserId),
                new NpgsqlParameter("categoryId", categoryId),
                new NpgsqlParameter("transactionId", Guid.NewGuid()));

            var error = await Assert.ThrowsAsync<PostgresException>(
                () => runner.ApplyThroughAsync("004"));

            Assert.Equal(PostgresErrorCodes.RaiseException, error.SqlState);
            Assert.Contains("another user", error.MessageText, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(3, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM schema_migrations"));
            Assert.Equal(
                0,
                await ScalarAsync<int>(
                    connectionString,
                    "SELECT count(*) FROM pg_constraint WHERE connamespace = current_schema()::regnamespace AND conname = 'fk_transactions_category_owner'"));
        }
        finally
        {
            await fixture.ExecuteAsync($"DROP SCHEMA IF EXISTS {schema} CASCADE");
        }
    }

    private static async Task ExecuteAsync(
        string connectionString,
        string sql,
        params NpgsqlParameter[] parameters)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<T> ScalarAsync<T>(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)Convert.ChangeType((await command.ExecuteScalarAsync())!, typeof(T));
    }
}
