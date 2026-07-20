using Npgsql;
using PoupaPlus.Application.Health;
using PoupaPlus.Infrastructure.Persistence;

namespace PoupaPlus.Infrastructure.Health;

public sealed class PostgresReadinessProbe(INpgsqlConnectionFactory connectionFactory) : IReadinessProbe
{
    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT 1;", connection)
            {
                CommandTimeout = connectionFactory.CommandTimeoutSeconds
            };
            return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) == 1;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
