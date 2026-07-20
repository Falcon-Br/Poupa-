using Npgsql;
using PoupaPlus.Infrastructure.Persistence.Migrations;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class DefaultCategoryMigrationTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Migration_MergesCasaIntoMoradiaAndReassignsReferences()
    {
        var schema = $"categories_{Guid.NewGuid():N}";
        await fixture.ExecuteAsync($"CREATE SCHEMA {schema}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            SearchPath = schema
        }.ConnectionString;
        var runner = CreateRunner(connectionString);

        try
        {
            await runner.ApplyThroughAsync("004");
            var userId = Guid.NewGuid();
            var casaId = Guid.NewGuid();
            var moradiaId = Guid.NewGuid();
            await ExecuteAsync(
                connectionString,
                """
                INSERT INTO users (id, name, email)
                VALUES (@userId, 'Category migration', 'category-migration@example.test');
                INSERT INTO categories (id, user_id, name, color)
                VALUES
                    (@casaId, @userId, 'Casa', '#000000'),
                    (@moradiaId, @userId, 'Moradia', '#ffffff');
                INSERT INTO transactions (id, user_id, kind, description, amount, category_id, occurred_at)
                VALUES (@transactionId, @userId, 'fixed_expense', 'Rent', 1000, @casaId, DATE '2026-07-01');
                INSERT INTO budgets (
                    id, user_id, category_id, name, color, budget_kind, monthly_amount,
                    limit_amount, allocation_mode, allocation_value, preset, is_automatic)
                VALUES (
                    @budgetId, @userId, @casaId, 'Housing', '#000000', 'expense', 1000,
                    1000, 'fixed', 1000, 'essential', true);
                INSERT INTO sync_queue (id, user_id, entity, entity_id, operation, status)
                VALUES (@queueId, @userId, 'category', @casaId, 'create', 'pending');
                INSERT INTO sync_changes (user_id, entity, entity_id, entity_version, operation)
                VALUES (@userId, 'category', @casaId, 1, 'upsert');
                """,
                new NpgsqlParameter("userId", userId),
                new NpgsqlParameter("casaId", casaId),
                new NpgsqlParameter("moradiaId", moradiaId),
                new NpgsqlParameter("transactionId", Guid.NewGuid()),
                new NpgsqlParameter("budgetId", Guid.NewGuid()),
                new NpgsqlParameter("queueId", Guid.NewGuid()));

            await runner.ApplyThroughAsync("005");

            Assert.Equal(20, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM categories WHERE user_id = @userId", new NpgsqlParameter("userId", userId)));
            Assert.Equal(1, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM categories WHERE user_id = @userId AND name = 'Moradia' AND template_code = 'housing'", new NpgsqlParameter("userId", userId)));
            Assert.Equal(0, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM categories WHERE id = @casaId", new NpgsqlParameter("casaId", casaId)));
            Assert.Equal(1, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM transactions WHERE category_id = @moradiaId", new NpgsqlParameter("moradiaId", moradiaId)));
            Assert.Equal(1, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM budgets WHERE category_id = @moradiaId", new NpgsqlParameter("moradiaId", moradiaId)));
            Assert.Equal(1, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM sync_queue WHERE entity_id = @moradiaId", new NpgsqlParameter("moradiaId", moradiaId)));
            Assert.Equal(1, await ScalarAsync<int>(connectionString, "SELECT count(*) FROM sync_changes WHERE entity_id = @moradiaId", new NpgsqlParameter("moradiaId", moradiaId)));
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
