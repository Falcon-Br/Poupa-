using Npgsql;
using PoupaPlus.Application.Authentication;
using PoupaPlus.Domain.Accounts;

namespace PoupaPlus.Infrastructure.Persistence.Repositories;

public sealed class NpgsqlAccountSessionRepository(INpgsqlConnectionFactory connectionFactory)
    : IAccountSessionRepository
{
    public async Task AddAsync(AccountSession session, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            INSERT INTO account_sessions (id, user_id, created_at, expires_at)
            VALUES (@id, @userId, @createdAt, @expiresAt)
            """,
            connection);
        command.Parameters.AddWithValue("id", session.Id);
        command.Parameters.AddWithValue("userId", session.UserId);
        command.Parameters.AddWithValue("createdAt", session.CreatedAt);
        command.Parameters.AddWithValue("expiresAt", session.ExpiresAt);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> IsActiveAsync(
        Guid sessionId,
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            SELECT EXISTS (
                SELECT 1
                FROM account_sessions
                WHERE id = @sessionId
                  AND user_id = @userId
                  AND revoked_at IS NULL
                  AND expires_at > @now)
            """,
            connection);
        command.Parameters.AddWithValue("sessionId", sessionId);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("now", now);
        return Convert.ToBoolean(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task RevokeAsync(
        Guid sessionId,
        Guid userId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            UPDATE account_sessions
            SET revoked_at = @revokedAt
            WHERE id = @sessionId
              AND user_id = @userId
              AND revoked_at IS NULL
            """,
            connection);
        command.Parameters.AddWithValue("sessionId", sessionId);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("revokedAt", revokedAt);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RevokeAllAsync(
        Guid userId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            UPDATE account_sessions
            SET revoked_at = @revokedAt
            WHERE user_id = @userId
              AND revoked_at IS NULL
            """,
            connection);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("revokedAt", revokedAt);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private NpgsqlCommand CreateCommand(string sql, NpgsqlConnection connection)
        => new(sql, connection) { CommandTimeout = connectionFactory.CommandTimeoutSeconds };
}
