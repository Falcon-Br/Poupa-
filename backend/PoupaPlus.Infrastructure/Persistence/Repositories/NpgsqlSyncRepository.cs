using Npgsql;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Sync;

namespace PoupaPlus.Infrastructure.Persistence.Repositories;

public sealed class NpgsqlSyncRepository(INpgsqlConnectionFactory connectionFactory) : ISyncRepository
{
    public async Task<SyncReceipt?> FindReceiptAsync(
        Guid userId,
        Guid queueItemId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            "SELECT status, created_at FROM sync_queue WHERE id = @id AND user_id = @userId",
            connection);
        command.Parameters.AddWithValue("id", queueItemId);
        command.Parameters.AddWithValue("userId", userId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new SyncReceipt(
            userId,
            queueItemId,
            reader.GetString(0) == "synced" ? SyncReceiptStatus.Synced : SyncReceiptStatus.Failed,
            null,
            reader.GetFieldValue<DateTimeOffset>(1));
    }

    public async Task SaveReceiptAsync(
        SyncReceipt receipt,
        string entity,
        Guid entityId,
        string operation,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            INSERT INTO sync_queue (id, user_id, entity, entity_id, operation, status)
            VALUES (@id, @userId, @entity, @entityId, @operation, @status)
            ON CONFLICT (id) DO UPDATE
            SET entity = EXCLUDED.entity,
                entity_id = EXCLUDED.entity_id,
                operation = EXCLUDED.operation,
                status = EXCLUDED.status
            WHERE sync_queue.user_id = @userId;
            """,
            connection);
        command.Parameters.AddWithValue("id", receipt.QueueItemId);
        command.Parameters.AddWithValue("userId", receipt.UserId);
        command.Parameters.AddWithValue("entity", entity);
        command.Parameters.AddWithValue("entityId", entityId);
        command.Parameters.AddWithValue("operation", operation.ToLowerInvariant());
        command.Parameters.AddWithValue("status", receipt.Status == SyncReceiptStatus.Synced ? "synced" : "failed");
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException("The sync receipt could not be persisted in the requested user scope.");
        }
    }

    private NpgsqlCommand CreateCommand(string sql, NpgsqlConnection connection)
        => new(sql, connection) { CommandTimeout = connectionFactory.CommandTimeoutSeconds };
}
