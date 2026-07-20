using Npgsql;

namespace PoupaPlus.Infrastructure.Persistence;

public interface INpgsqlConnectionFactory
{
    int CommandTimeoutSeconds { get; }

    Task<NpgsqlConnection> OpenConnectionAsync(CancellationToken cancellationToken = default);
}

public sealed class NpgsqlConnectionFactory : INpgsqlConnectionFactory
{
    private readonly string _connectionString;

    public NpgsqlConnectionFactory(DatabaseOptions options)
    {
        options.Validate();
        _connectionString = options.ConnectionString;
        CommandTimeoutSeconds = options.CommandTimeoutSeconds;
    }

    public int CommandTimeoutSeconds { get; }

    public async Task<NpgsqlConnection> OpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new NpgsqlConnection(_connectionString);

        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
