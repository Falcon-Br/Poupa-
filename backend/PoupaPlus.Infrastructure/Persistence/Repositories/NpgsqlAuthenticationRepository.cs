using Npgsql;
using PoupaPlus.Application.Authentication;
using PoupaPlus.Domain.Accounts;

namespace PoupaPlus.Infrastructure.Persistence.Repositories;

public sealed class NpgsqlAuthenticationRepository(INpgsqlConnectionFactory connectionFactory) : IAuthenticationRepository
{
    public async Task<Account> UpsertLocalIdentityAsync(
        Guid? requestedId,
        string name,
        string normalizedEmail,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            INSERT INTO users (id, name, email)
            VALUES (@id, @name, @email)
            ON CONFLICT (email) DO UPDATE SET name = EXCLUDED.name
            RETURNING id, name, email, password_hash, created_at;
            """,
            connection);
        command.Parameters.AddWithValue("id", requestedId ?? Guid.NewGuid());
        command.Parameters.AddWithValue("name", name);
        command.Parameters.AddWithValue("email", normalizedEmail);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return ReadAccount(reader);
    }

    public async Task<Account?> RegisterAsync(Account account, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            INSERT INTO users (id, name, email, password_hash)
            VALUES (@id, @name, @email, @passwordHash)
            ON CONFLICT (email) DO UPDATE
            SET name = EXCLUDED.name,
                password_hash = EXCLUDED.password_hash
            WHERE users.password_hash IS NULL
            RETURNING id, name, email, password_hash, created_at;
            """,
            connection);
        command.Parameters.AddWithValue("id", account.Id);
        command.Parameters.AddWithValue("name", account.Name);
        command.Parameters.AddWithValue("email", account.Email);
        command.Parameters.AddWithValue("passwordHash", account.PasswordHash!);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadAccount(reader) : null;
    }

    public async Task<Account?> FindByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            "SELECT id, name, email, password_hash, created_at FROM users WHERE email = @email LIMIT 1",
            connection);
        command.Parameters.AddWithValue("email", normalizedEmail);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadAccount(reader) : null;
    }

    public async Task<bool> UpgradePasswordHashAsync(
        Guid userId,
        string currentPasswordHash,
        string newPasswordHash,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            UPDATE users
            SET password_hash = @newPasswordHash
            WHERE id = @userId
              AND password_hash = @currentPasswordHash
            """,
            connection);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("currentPasswordHash", currentPasswordHash);
        command.Parameters.AddWithValue("newPasswordHash", newPasswordHash);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<IReadOnlyCollection<Account>> ListAsync(CancellationToken cancellationToken = default)
    {
        var accounts = new List<Account>();
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            "SELECT id, name, email, password_hash, created_at FROM users ORDER BY name, email, id",
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            accounts.Add(ReadAccount(reader));
        }

        return accounts;
    }

    public async Task SavePasswordResetTokenAsync(
        Guid userId,
        string tokenHash,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            WITH invalidated AS (
                UPDATE password_reset_tokens
                SET used_at = now()
                WHERE user_id = @userId
                  AND used_at IS NULL
            )
            INSERT INTO password_reset_tokens (id, user_id, token_hash, expires_at)
            SELECT @id, users.id, @tokenHash, @expiresAt
            FROM users
            WHERE users.id = @userId
            """,
            connection);
        command.Parameters.AddWithValue("id", Guid.NewGuid());
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("tokenHash", tokenHash);
        command.Parameters.AddWithValue("expiresAt", expiresAt);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> ConsumePasswordResetAsync(
        string normalizedEmail,
        string tokenHash,
        string newPasswordHash,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var tokenCommand = new NpgsqlCommand(
            """
            SELECT reset_tokens.id, reset_tokens.user_id
            FROM password_reset_tokens reset_tokens
            INNER JOIN users ON users.id = reset_tokens.user_id
            WHERE users.email = @email
              AND reset_tokens.token_hash = @tokenHash
              AND reset_tokens.used_at IS NULL
              AND reset_tokens.expires_at > now()
            ORDER BY reset_tokens.created_at DESC
            LIMIT 1
            FOR UPDATE;
            """,
            connection,
            transaction)
        {
            CommandTimeout = connectionFactory.CommandTimeoutSeconds
        };
        tokenCommand.Parameters.AddWithValue("email", normalizedEmail);
        tokenCommand.Parameters.AddWithValue("tokenHash", tokenHash);

        Guid? tokenId = null;
        Guid? userId = null;
        await using (var reader = await tokenCommand.ExecuteReaderAsync(cancellationToken))
        {
            if (await reader.ReadAsync(cancellationToken))
            {
                tokenId = reader.GetGuid(0);
                userId = reader.GetGuid(1);
            }
        }

        if (tokenId is null || userId is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await using var passwordCommand = new NpgsqlCommand(
            "UPDATE users SET password_hash = @passwordHash WHERE id = @userId",
            connection,
            transaction)
        {
            CommandTimeout = connectionFactory.CommandTimeoutSeconds
        };
        passwordCommand.Parameters.AddWithValue("passwordHash", newPasswordHash);
        passwordCommand.Parameters.AddWithValue("userId", userId.Value);
        await passwordCommand.ExecuteNonQueryAsync(cancellationToken);

        await using var invalidateTokensCommand = new NpgsqlCommand(
            "UPDATE password_reset_tokens SET used_at = now() WHERE user_id = @userId AND used_at IS NULL",
            connection,
            transaction)
        {
            CommandTimeout = connectionFactory.CommandTimeoutSeconds
        };
        invalidateTokensCommand.Parameters.AddWithValue("userId", userId.Value);
        await invalidateTokensCommand.ExecuteNonQueryAsync(cancellationToken);

        await using var revokeSessionsCommand = new NpgsqlCommand(
            "UPDATE account_sessions SET revoked_at = now() WHERE user_id = @userId AND revoked_at IS NULL",
            connection,
            transaction)
        {
            CommandTimeout = connectionFactory.CommandTimeoutSeconds
        };
        revokeSessionsCommand.Parameters.AddWithValue("userId", userId.Value);
        await revokeSessionsCommand.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private NpgsqlCommand CreateCommand(string sql, NpgsqlConnection connection)
        => new(sql, connection) { CommandTimeout = connectionFactory.CommandTimeoutSeconds };

    private static Account ReadAccount(NpgsqlDataReader reader) => new(
        reader.GetGuid(0),
        reader.GetString(1),
        reader.GetString(2),
        reader.IsDBNull(3) ? null : reader.GetString(3),
        reader.GetFieldValue<DateTimeOffset>(4));
}
