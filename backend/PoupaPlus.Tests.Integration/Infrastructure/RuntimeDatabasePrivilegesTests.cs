using Npgsql;
using PoupaPlus.Infrastructure.Persistence.Migrations;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class RuntimeDatabasePrivilegesTests(PostgresFixture fixture)
{
    [Fact]
    public async Task RuntimeRole_CanUseDmlButCannotUseDdl()
    {
        var roleName = $"runtime_{Guid.NewGuid():N}";
        var password = $"Runtime-{Guid.NewGuid():N}!";
        var quotedRole = new NpgsqlCommandBuilder().QuoteIdentifier(roleName);
        await fixture.ExecuteAsync($"CREATE ROLE {quotedRole} LOGIN PASSWORD '{password}' NOSUPERUSER NOCREATEDB NOCREATEROLE");
        var runtimeConnectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Username = roleName,
            Password = password,
            Pooling = false
        }.ConnectionString;

        try
        {
            var options = new MigrationDatabaseOptions
            {
                ConnectionString = fixture.ConnectionString,
                RuntimeConnectionString = runtimeConnectionString,
                RuntimeRoleName = roleName,
                CommandTimeoutSeconds = 30
            };
            options.Validate();
            var runner = new SqlMigrationRunner(options, new EmbeddedMigrationCatalog());
            await runner.ApplyAsync();

            var userId = Guid.NewGuid();
            await ExecuteAsync(
                runtimeConnectionString,
                "INSERT INTO users (id, name, email) VALUES (@id, 'Runtime DML', @email)",
                new NpgsqlParameter("id", userId),
                new NpgsqlParameter("email", $"{userId:N}@example.test"));

            var ddlError = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(
                runtimeConnectionString,
                "CREATE TABLE runtime_must_not_create_objects (id integer)"));

            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ddlError.SqlState);
            Assert.Equal(1, await fixture.ScalarAsync<int>(
                "SELECT count(*) FROM users WHERE id = @id",
                new NpgsqlParameter("id", userId)));
        }
        finally
        {
            await fixture.ExecuteAsync($"""
                ALTER DEFAULT PRIVILEGES IN SCHEMA public
                    REVOKE SELECT, INSERT, UPDATE, DELETE ON TABLES FROM {quotedRole};
                ALTER DEFAULT PRIVILEGES IN SCHEMA public
                    REVOKE USAGE, SELECT ON SEQUENCES FROM {quotedRole};
                DROP OWNED BY {quotedRole};
                DROP ROLE {quotedRole};
                """);
        }
    }

    [Fact]
    public void MigrationOptions_RejectTheRuntimeCredentialAsMigrationCredential()
    {
        var options = new MigrationDatabaseOptions
        {
            ConnectionString = fixture.ConnectionString,
            RuntimeConnectionString = fixture.ConnectionString,
            RuntimeRoleName = new NpgsqlConnectionStringBuilder(fixture.ConnectionString).Username,
            CommandTimeoutSeconds = 30
        };

        Assert.Throws<InvalidOperationException>(options.Validate);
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
}
