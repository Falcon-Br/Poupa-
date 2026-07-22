using Npgsql;
using PoupaPlus.Infrastructure.Persistence.Migrations;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class FullMigrationLifecycleTests(PostgresFixture fixture)
{
    [Fact]
    public async Task BaselineToCurrent_PreservesFinancialTotals_IsIdempotent_AndSupportsApplicationRollback()
    {
        var schema = $"lifecycle_{Guid.NewGuid():N}";
        await fixture.ExecuteAsync($"CREATE SCHEMA {schema}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            SearchPath = schema
        }.ConnectionString;
        var runner = CreateRunner(connectionString);

        try
        {
            await runner.ApplyThroughAsync("001");
            var userId = Guid.NewGuid();
            var categoryId = Guid.NewGuid();
            await ExecuteAsync(
                connectionString,
                "INSERT INTO users (id, name, email) VALUES (@userId, 'Rollback user', @email)",
                new NpgsqlParameter("userId", userId),
                new NpgsqlParameter("email", $"{userId:N}@example.test"));
            await ExecuteAsync(
                connectionString,
                "INSERT INTO categories (id, user_id, name, color) VALUES (@categoryId, @userId, 'Personalizada', '#123456')",
                new NpgsqlParameter("categoryId", categoryId),
                new NpgsqlParameter("userId", userId));
            await ExecuteAsync(
                connectionString,
                """
                INSERT INTO transactions (id, user_id, kind, description, amount, category_id, occurred_at)
                VALUES
                    (@incomeId, @userId, 'income', 'Salário legado', 4000, @categoryId, DATE '2026-06-01'),
                    (@fixedId, @userId, 'fixed_expense', 'Aluguel', 1200, @categoryId, DATE '2026-06-02'),
                    (@variableId, @userId, 'variable_expense', 'Mercado', 350.50, @categoryId, DATE '2026-06-03');
                """,
                new NpgsqlParameter("incomeId", Guid.NewGuid()),
                new NpgsqlParameter("fixedId", Guid.NewGuid()),
                new NpgsqlParameter("variableId", Guid.NewGuid()),
                new NpgsqlParameter("userId", userId),
                new NpgsqlParameter("categoryId", categoryId));

            var countBefore = await ScalarAsync<long>(connectionString, "SELECT count(*) FROM transactions");
            var sumBefore = await ScalarAsync<decimal>(connectionString, "SELECT sum(amount) FROM transactions");

            var migration = await runner.ApplyAsync();

            Assert.Equal(["002", "003", "004", "005", "006", "007"], migration.AppliedVersions);
            Assert.Equal(7, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM schema_migrations"));
            Assert.Equal(countBefore, await ScalarAsync<long>(connectionString, "SELECT count(*) FROM transactions"));
            Assert.Equal(sumBefore, await ScalarAsync<decimal>(connectionString, "SELECT sum(amount) FROM transactions"));
            Assert.Equal(1, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM transactions WHERE kind = 'fixed_income'"));
            Assert.Equal(1, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM transactions WHERE kind = 'fixed_expense'"));
            Assert.Equal(1, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM transactions WHERE kind = 'variable_expense'"));
            Assert.Equal(4000m, await ScalarAsync<decimal>(connectionString, "SELECT sum(amount) FROM transactions WHERE kind = 'fixed_income'"));
            Assert.Equal(1200m, await ScalarAsync<decimal>(connectionString, "SELECT sum(amount) FROM transactions WHERE kind = 'fixed_expense'"));
            Assert.Equal(350.50m, await ScalarAsync<decimal>(connectionString, "SELECT sum(amount) FROM transactions WHERE kind = 'variable_expense'"));
            Assert.Equal(0, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM transactions WHERE kind = 'variable_income'"));

            var rerun = await runner.ApplyAsync();
            Assert.Equal(0, rerun.AppliedCount);

            var rollbackTransactionId = Guid.NewGuid();
            await ExecuteAsync(
                connectionString,
                """
                INSERT INTO transactions (id, user_id, kind, description, amount, category_id, occurred_at)
                VALUES (@id, @userId, 'income', 'API anterior', 500, @categoryId, DATE '2026-06-04')
                """,
                new NpgsqlParameter("id", rollbackTransactionId),
                new NpgsqlParameter("userId", userId),
                new NpgsqlParameter("categoryId", categoryId));

            Assert.Equal(
                "fixed_income",
                await ScalarAsync<string>(
                    connectionString,
                    "SELECT kind FROM transactions WHERE id = @id",
                    new NpgsqlParameter("id", rollbackTransactionId)));
            Assert.Equal(
                1,
                await ScalarAsync<int>(
                    connectionString,
                    """
                    SELECT count(*)
                    FROM transactions
                    WHERE id = @id
                      AND user_id = @userId
                      AND description = 'API anterior'
                      AND amount = 500
                      AND category_id = @categoryId
                      AND occurred_at = DATE '2026-06-04'
                    """,
                    new NpgsqlParameter("id", rollbackTransactionId),
                    new NpgsqlParameter("userId", userId),
                    new NpgsqlParameter("categoryId", categoryId)));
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

    private static async Task<T> ScalarAsync<T>(
        string connectionString,
        string sql,
        params NpgsqlParameter[] parameters)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        return (T)Convert.ChangeType((await command.ExecuteScalarAsync())!, typeof(T));
    }
}
