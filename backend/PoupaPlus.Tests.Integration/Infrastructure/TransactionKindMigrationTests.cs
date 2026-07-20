using Npgsql;
using PoupaPlus.Infrastructure.Persistence.Migrations;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class TransactionKindMigrationTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Migration_BackfillsLegacyIncomeAndPreservesCountsAndSums()
    {
        var schema = $"migration_{Guid.NewGuid():N}";
        await fixture.ExecuteAsync($"CREATE SCHEMA {schema}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            SearchPath = schema
        }.ConnectionString;
        var runner = CreateRunner(connectionString);

        try
        {
            await runner.ApplyThroughAsync("001");
            var baselineRerun = await runner.ApplyThroughAsync("001");
            Assert.Equal(0, baselineRerun.AppliedCount);
            Assert.Equal(1, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM schema_migrations"));
            var userId = Guid.NewGuid();
            await ExecuteAsync(
                connectionString,
                "INSERT INTO users (id, name, email) VALUES (@id, 'Migration user', 'migration@example.test')",
                new NpgsqlParameter("id", userId));
            await ExecuteAsync(
                connectionString,
                """
                INSERT INTO transactions (id, user_id, kind, description, amount, occurred_at)
                VALUES
                    (@legacyId, @userId, 'income', 'Legacy income', 1000, DATE '2026-06-01'),
                    (@fixedId, @userId, 'fixed_expense', 'Rent', 400, DATE '2026-06-02'),
                    (@variableId, @userId, 'variable_expense', 'Food', 100, DATE '2026-06-03');
                """,
                new NpgsqlParameter("legacyId", Guid.NewGuid()),
                new NpgsqlParameter("fixedId", Guid.NewGuid()),
                new NpgsqlParameter("variableId", Guid.NewGuid()),
                new NpgsqlParameter("userId", userId));

            var countBefore = await ScalarAsync<long>(connectionString, "SELECT count(*) FROM transactions");
            var sumBefore = await ScalarAsync<decimal>(connectionString, "SELECT sum(amount) FROM transactions");

            var result = await runner.ApplyThroughAsync("002");

            Assert.Equal(["002"], result.AppliedVersions);
            Assert.Equal(countBefore, await ScalarAsync<long>(connectionString, "SELECT count(*) FROM transactions"));
            Assert.Equal(sumBefore, await ScalarAsync<decimal>(connectionString, "SELECT sum(amount) FROM transactions"));
            Assert.Equal(1, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM transactions WHERE kind = 'fixed_income'"));
            Assert.Equal(0, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM transactions WHERE kind = 'income'"));

            await ExecuteAsync(
                connectionString,
                "INSERT INTO transactions (id, user_id, kind, description, amount, occurred_at) VALUES (@id, @userId, 'variable_income', 'Freelance', 250, DATE '2026-06-04')",
                new NpgsqlParameter("id", Guid.NewGuid()),
                new NpgsqlParameter("userId", userId));

            await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(
                connectionString,
                "INSERT INTO transactions (id, user_id, kind, description, amount, occurred_at) VALUES (@id, @userId, 'income', 'Rejected legacy kind', 1, DATE '2026-06-05')",
                new NpgsqlParameter("id", Guid.NewGuid()),
                new NpgsqlParameter("userId", userId)));
        }
        finally
        {
            await fixture.ExecuteAsync($"DROP SCHEMA IF EXISTS {schema} CASCADE");
        }
    }

    private static SqlMigrationRunner CreateRunner(string connectionString) => new(
        new MigrationDatabaseOptions
        {
            ConnectionString = connectionString,
            CommandTimeoutSeconds = 30
        },
        new EmbeddedMigrationCatalog());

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
