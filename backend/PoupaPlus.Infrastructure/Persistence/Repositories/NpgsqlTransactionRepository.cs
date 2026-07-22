using Npgsql;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Infrastructure.Persistence.Repositories;

public sealed class NpgsqlTransactionRepository(INpgsqlConnectionFactory connectionFactory) : ITransactionRepository
{
    public async Task<TransactionRecord?> FindAsync(
        Guid userId,
        Guid transactionId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            "SELECT id, user_id, kind, description, details, amount, category_id, occurred_at, created_at FROM transactions WHERE id = @id AND user_id = @userId",
            connection);
        command.Parameters.AddWithValue("id", transactionId);
        command.Parameters.AddWithValue("userId", userId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadTransaction(reader) : null;
    }

    public async Task<IReadOnlyCollection<TransactionRecord>> ListAsync(
        Guid userId,
        TransactionQuery query,
        CancellationToken cancellationToken = default)
    {
        var transactions = new List<TransactionRecord>();
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var (whereClause, parameters) = BuildScope(userId, query.From, query.To);
        await using var command = CreateCommand(
            $"""
            SELECT id, user_id, kind, description, details, amount, category_id, occurred_at, created_at
            FROM transactions
            {whereClause}
            ORDER BY occurred_at DESC, created_at DESC, id DESC
            LIMIT @limit OFFSET @offset;
            """,
            connection);
        command.Parameters.AddRange(parameters);
        command.Parameters.AddWithValue("limit", query.Limit);
        command.Parameters.AddWithValue("offset", query.Offset);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            transactions.Add(ReadTransaction(reader));
        }

        return transactions;
    }

    public async Task<int> CountAsync(
        Guid userId,
        DateOnly? from,
        DateOnly? to,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var (whereClause, parameters) = BuildScope(userId, from, to);
        await using var command = CreateCommand($"SELECT COUNT(*) FROM transactions {whereClause}", connection);
        command.Parameters.AddRange(parameters);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task<TransactionRecord> UpsertAsync(
        Guid userId,
        TransactionRecord transaction,
        CancellationToken cancellationToken = default)
    {
        EnsureOwner(userId, transaction);
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        return await ExecuteUpsertAsync(userId, transaction, connection, null, cancellationToken);
    }

    public async Task<IReadOnlyCollection<TransactionRecord>> UpsertManyAsync(
        Guid userId,
        IReadOnlyCollection<TransactionRecord> transactions,
        CancellationToken cancellationToken = default)
    {
        if (transactions.Count == 0)
        {
            return [];
        }

        foreach (var transaction in transactions)
        {
            EnsureOwner(userId, transaction);
        }

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var databaseTransaction = await connection.BeginTransactionAsync(cancellationToken);
        var persisted = new List<TransactionRecord>(transactions.Count);
        foreach (var transaction in transactions)
        {
            persisted.Add(await ExecuteUpsertAsync(
                userId,
                transaction,
                connection,
                databaseTransaction,
                cancellationToken));
        }

        await databaseTransaction.CommitAsync(cancellationToken);
        return persisted;
    }

    public async Task<int> DeleteAsync(
        Guid userId,
        IReadOnlyCollection<Guid> transactionIds,
        CancellationToken cancellationToken = default)
    {
        var ids = transactionIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return 0;
        }

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            "DELETE FROM transactions WHERE user_id = @userId AND id = ANY(@ids)",
            connection);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("ids", ids);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<TransactionRecord> ExecuteUpsertAsync(
        Guid userId,
        TransactionRecord transaction,
        NpgsqlConnection connection,
        NpgsqlTransaction? databaseTransaction,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO transactions (id, user_id, kind, description, details, amount, category_id, occurred_at)
            VALUES (@id, @userId, @kind, @description, @details, @amount, @categoryId, @occurredAt)
            ON CONFLICT (id) DO UPDATE
            SET kind = EXCLUDED.kind,
                description = EXCLUDED.description,
                details = EXCLUDED.details,
                amount = EXCLUDED.amount,
                category_id = EXCLUDED.category_id,
                occurred_at = EXCLUDED.occurred_at
            WHERE transactions.user_id = @userId
            RETURNING id, user_id, kind, description, details, amount, category_id, occurred_at, created_at;
            """,
            connection,
            databaseTransaction)
        {
            CommandTimeout = connectionFactory.CommandTimeoutSeconds
        };
        command.Parameters.AddWithValue("id", transaction.Id);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("kind", ToDatabaseKind(transaction.Kind));
        command.Parameters.AddWithValue("description", transaction.Description);
        command.Parameters.AddWithValue("details", (object?)transaction.Details ?? DBNull.Value);
        command.Parameters.AddWithValue("amount", transaction.Amount);
        command.Parameters.AddWithValue("categoryId", (object?)transaction.CategoryId ?? DBNull.Value);
        command.Parameters.AddWithValue("occurredAt", transaction.OccurredAt);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("The transaction could not be persisted in the requested owner scope.");
        }

        return ReadTransaction(reader);
    }

    private NpgsqlCommand CreateCommand(string sql, NpgsqlConnection connection)
        => new(sql, connection) { CommandTimeout = connectionFactory.CommandTimeoutSeconds };

    private static (string WhereClause, NpgsqlParameter[] Parameters) BuildScope(
        Guid userId,
        DateOnly? from,
        DateOnly? to)
    {
        var parameters = new List<NpgsqlParameter> { new("userId", userId) };
        var filters = new List<string> { "user_id = @userId" };
        if (from.HasValue)
        {
            filters.Add("occurred_at >= @from");
            parameters.Add(new NpgsqlParameter("from", from.Value));
        }

        if (to.HasValue)
        {
            filters.Add("occurred_at < @to");
            parameters.Add(new NpgsqlParameter("to", to.Value));
        }

        return ($"WHERE {string.Join(" AND ", filters)}", parameters.ToArray());
    }

    private static void EnsureOwner(Guid userId, TransactionRecord transaction)
    {
        if (transaction.UserId != userId)
        {
            throw new InvalidOperationException("Transaction ownership does not match the repository scope.");
        }
    }

    private static string ToDatabaseKind(TransactionKind kind) => kind switch
    {
        TransactionKind.Income => "fixed_income",
        TransactionKind.FixedIncome => "fixed_income",
        TransactionKind.VariableIncome => "variable_income",
        TransactionKind.FixedExpense => "fixed_expense",
        TransactionKind.VariableExpense => "variable_expense",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unsupported transaction kind.")
    };

    private static TransactionKind FromDatabaseKind(string kind) => kind switch
    {
        "income" => TransactionKind.FixedIncome,
        "fixed_income" => TransactionKind.FixedIncome,
        "variable_income" => TransactionKind.VariableIncome,
        "fixed_expense" => TransactionKind.FixedExpense,
        "variable_expense" => TransactionKind.VariableExpense,
        _ => throw new InvalidOperationException($"Unsupported transaction kind '{kind}' in persistence.")
    };

    private static TransactionRecord ReadTransaction(NpgsqlDataReader reader) => new(
        reader.GetGuid(0),
        reader.GetGuid(1),
        FromDatabaseKind(reader.GetString(2)),
        reader.GetString(3),
        reader.GetDecimal(5),
        reader.IsDBNull(6) ? null : reader.GetGuid(6),
        reader.GetFieldValue<DateOnly>(7),
        reader.GetFieldValue<DateTimeOffset>(8),
        reader.IsDBNull(4) ? null : reader.GetString(4));
}
