using Npgsql;
using PoupaPlus.Application.Persistence;

namespace PoupaPlus.Infrastructure.Persistence;

public interface INpgsqlUnitOfWorkSession : IUnitOfWorkSession
{
    NpgsqlConnection Connection { get; }

    NpgsqlTransaction Transaction { get; }

    int CommandTimeoutSeconds { get; }
}

public sealed class NpgsqlUnitOfWork(INpgsqlConnectionFactory connectionFactory) : IUnitOfWork
{
    public async Task<IUnitOfWorkSession> BeginAsync(CancellationToken cancellationToken = default)
    {
        var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        try
        {
            var transaction = await connection.BeginTransactionAsync(cancellationToken);
            return new NpgsqlUnitOfWorkSession(
                connection,
                transaction,
                connectionFactory.CommandTimeoutSeconds);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}

internal sealed class NpgsqlUnitOfWorkSession(
    NpgsqlConnection connection,
    NpgsqlTransaction transaction,
    int commandTimeoutSeconds) : INpgsqlUnitOfWorkSession
{
    private bool _completed;

    public NpgsqlConnection Connection { get; } = connection;

    public NpgsqlTransaction Transaction { get; } = transaction;

    public int CommandTimeoutSeconds { get; } = commandTimeoutSeconds;

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        EnsureNotCompleted();
        await Transaction.CommitAsync(cancellationToken);
        _completed = true;
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        EnsureNotCompleted();
        await Transaction.RollbackAsync(cancellationToken);
        _completed = true;
    }

    public async ValueTask DisposeAsync()
    {
        await Transaction.DisposeAsync();
        await Connection.DisposeAsync();
    }

    private void EnsureNotCompleted()
    {
        if (_completed)
        {
            throw new InvalidOperationException("The database transaction has already completed.");
        }
    }
}
