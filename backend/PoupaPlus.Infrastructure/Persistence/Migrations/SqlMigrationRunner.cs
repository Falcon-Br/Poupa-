using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Npgsql;

namespace PoupaPlus.Infrastructure.Persistence.Migrations;

public sealed record SqlMigration(string Version, string Name, string Sql, string Checksum);

public sealed record MigrationRunResult(int AppliedCount, IReadOnlyCollection<string> AppliedVersions);

public sealed class SchemaVersionMismatchException(string message) : InvalidOperationException(message);

public sealed class EmbeddedMigrationCatalog
{
    private const string ResourceMarker = ".Persistence.Migrations.Scripts.";
    private readonly Assembly assembly = typeof(EmbeddedMigrationCatalog).Assembly;

    public IReadOnlyList<SqlMigration> GetMigrations()
    {
        return assembly.GetManifestResourceNames()
            .Where(name => name.Contains(ResourceMarker, StringComparison.Ordinal) && name.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
            .OrderBy(name => name, StringComparer.Ordinal)
            .Select(ReadMigration)
            .ToArray();
    }

    private SqlMigration ReadMigration(string resourceName)
    {
        var fileName = resourceName[(resourceName.IndexOf(ResourceMarker, StringComparison.Ordinal) + ResourceMarker.Length)..];
        var separator = fileName.IndexOf('_');
        if (separator <= 0)
        {
            throw new InvalidOperationException($"Migration resource '{fileName}' must follow the '<version>_<name>.sql' convention.");
        }

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Migration resource '{resourceName}' was not found.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var sql = reader.ReadToEnd();
        var checksum = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sql)));
        return new SqlMigration(fileName[..separator], fileName, sql, checksum);
    }
}

public sealed class SqlMigrationRunner(
    MigrationDatabaseOptions options,
    EmbeddedMigrationCatalog catalog)
{
    private const long AdvisoryLockId = 7_220_801_501;

    public Task<MigrationRunResult> ApplyAsync(CancellationToken cancellationToken = default)
        => ApplyInternalAsync(null, cancellationToken);

    public Task<MigrationRunResult> ApplyThroughAsync(
        string targetVersion,
        CancellationToken cancellationToken = default)
    {
        if (!catalog.GetMigrations().Any(migration => migration.Version == targetVersion))
        {
            throw new ArgumentException($"Migration version {targetVersion} does not exist.", nameof(targetVersion));
        }

        return ApplyInternalAsync(targetVersion, cancellationToken);
    }

    private async Task<MigrationRunResult> ApplyInternalAsync(
        string? targetVersion,
        CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await AcquireLockAsync(connection, cancellationToken);

        try
        {
            await EnsureHistoryTableAsync(connection, cancellationToken);
            var applied = await ReadAppliedAsync(connection, cancellationToken);
            var appliedNow = new List<string>();

            foreach (var migration in catalog.GetMigrations())
            {
                if (applied.TryGetValue(migration.Version, out var checksum))
                {
                    if (!string.Equals(checksum, migration.Checksum, StringComparison.Ordinal))
                    {
                        throw new SchemaVersionMismatchException(
                            $"Migration {migration.Version} checksum differs from the applied history.");
                    }

                    if (migration.Version == targetVersion)
                    {
                        break;
                    }

                    continue;
                }

                await ApplyMigrationAsync(connection, migration, cancellationToken);
                appliedNow.Add(migration.Version);

                if (migration.Version == targetVersion)
                {
                    break;
                }
            }

            if (!string.IsNullOrWhiteSpace(options.RuntimeRoleName))
            {
                await ApplyRuntimePrivilegesAsync(connection, options.RuntimeRoleName, cancellationToken);
            }

            return new MigrationRunResult(appliedNow.Count, appliedNow);
        }
        finally
        {
            await ReleaseLockAsync(connection, cancellationToken);
        }
    }

    private async Task ApplyMigrationAsync(
        NpgsqlConnection connection,
        SqlMigration migration,
        CancellationToken cancellationToken)
    {
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using (var migrationCommand = CreateCommand(migration.Sql, connection, transaction))
        {
            await migrationCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var historyCommand = CreateCommand(
            "INSERT INTO schema_migrations (version, name, checksum) VALUES (@version, @name, @checksum)",
            connection,
            transaction))
        {
            historyCommand.Parameters.AddWithValue("version", migration.Version);
            historyCommand.Parameters.AddWithValue("name", migration.Name);
            historyCommand.Parameters.AddWithValue("checksum", migration.Checksum);
            await historyCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<Dictionary<string, string>> ReadAppliedAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        await using var command = CreateCommand(
            "SELECT version, checksum FROM schema_migrations ORDER BY version",
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(reader.GetString(0), reader.GetString(1));
        }

        return result;
    }

    private async Task EnsureHistoryTableAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS schema_migrations (
                version text PRIMARY KEY,
                name text NOT NULL,
                checksum text NOT NULL,
                applied_at timestamptz NOT NULL DEFAULT now()
            );
            """;
        await using var command = CreateCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task AcquireLockAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = CreateCommand("SELECT pg_advisory_lock(@lockId)", connection);
        command.Parameters.AddWithValue("lockId", AdvisoryLockId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task ReleaseLockAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = CreateCommand("SELECT pg_advisory_unlock(@lockId)", connection);
        command.Parameters.AddWithValue("lockId", AdvisoryLockId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task ApplyRuntimePrivilegesAsync(
        NpgsqlConnection connection,
        string runtimeRoleName,
        CancellationToken cancellationToken)
    {
        await using var metadataCommand = CreateCommand(
            "SELECT current_database(), current_schema()",
            connection);
        await using var reader = await metadataCommand.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        var databaseName = reader.GetString(0);
        var schemaName = reader.GetString(1);
        await reader.CloseAsync();

        var commandBuilder = new NpgsqlCommandBuilder();
        var role = commandBuilder.QuoteIdentifier(runtimeRoleName);
        var database = commandBuilder.QuoteIdentifier(databaseName);
        var schema = commandBuilder.QuoteIdentifier(schemaName);
        var sql = $"""
            REVOKE CREATE ON SCHEMA {schema} FROM PUBLIC;
            REVOKE TEMPORARY ON DATABASE {database} FROM PUBLIC;
            REVOKE ALL ON SCHEMA {schema} FROM {role};
            GRANT CONNECT ON DATABASE {database} TO {role};
            GRANT USAGE ON SCHEMA {schema} TO {role};
            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA {schema} TO {role};
            GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA {schema} TO {role};
            ALTER DEFAULT PRIVILEGES IN SCHEMA {schema}
                GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO {role};
            ALTER DEFAULT PRIVILEGES IN SCHEMA {schema}
                GRANT USAGE, SELECT ON SEQUENCES TO {role};
            """;
        await using var command = CreateCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private NpgsqlCommand CreateCommand(
        string sql,
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction = null)
        => new(sql, connection, transaction) { CommandTimeout = options.CommandTimeoutSeconds };
}

public sealed class RequiredSchemaVersionValidator(
    INpgsqlConnectionFactory connectionFactory,
    EmbeddedMigrationCatalog catalog)
{
    public async Task ValidateAsync(CancellationToken cancellationToken = default)
    {
        var expected = catalog.GetMigrations();
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var existsCommand = new NpgsqlCommand(
            "SELECT to_regclass('schema_migrations') IS NOT NULL",
            connection)
        {
            CommandTimeout = connectionFactory.CommandTimeoutSeconds
        };

        if (!Convert.ToBoolean(await existsCommand.ExecuteScalarAsync(cancellationToken)))
        {
            throw new SchemaVersionMismatchException(
                "Database migration history is missing. Run the explicit migration command before starting the API.");
        }

        await using var command = new NpgsqlCommand(
            "SELECT version, checksum FROM schema_migrations",
            connection)
        {
            CommandTimeout = connectionFactory.CommandTimeoutSeconds
        };
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var applied = new Dictionary<string, string>(StringComparer.Ordinal);
        while (await reader.ReadAsync(cancellationToken))
        {
            applied.Add(reader.GetString(0), reader.GetString(1));
        }

        foreach (var migration in expected)
        {
            if (!applied.TryGetValue(migration.Version, out var checksum))
            {
                throw new SchemaVersionMismatchException(
                    $"Required database migration {migration.Version} is not applied.");
            }

            if (!string.Equals(checksum, migration.Checksum, StringComparison.Ordinal))
            {
                throw new SchemaVersionMismatchException(
                    $"Applied database migration {migration.Version} has an unexpected checksum.");
            }
        }
    }
}

public sealed class MigrationDatabaseOptions
{
    public required string ConnectionString { get; init; }
    public string? RuntimeConnectionString { get; init; }
    public string? RuntimeRoleName { get; init; }
    public int CommandTimeoutSeconds { get; init; } = 60;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            throw new InvalidOperationException("A migration database connection string is required.");
        }

        if (CommandTimeoutSeconds <= 0)
        {
            throw new InvalidOperationException("Migration command timeout must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(RuntimeConnectionString) && string.IsNullOrWhiteSpace(RuntimeRoleName))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(RuntimeConnectionString) || string.IsNullOrWhiteSpace(RuntimeRoleName))
        {
            throw new InvalidOperationException(
                "Runtime connection string and role name are both required when applying runtime grants.");
        }

        var migrationUser = new NpgsqlConnectionStringBuilder(ConnectionString).Username;
        var runtimeUser = new NpgsqlConnectionStringBuilder(RuntimeConnectionString).Username;
        if (string.Equals(migrationUser, runtimeUser, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Migration and runtime database credentials must use different roles.");
        }

        if (!string.Equals(runtimeUser, RuntimeRoleName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The configured runtime role name must match the runtime connection-string username.");
        }
    }
}
