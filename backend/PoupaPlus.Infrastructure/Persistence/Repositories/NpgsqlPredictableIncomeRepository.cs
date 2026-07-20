using Npgsql;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Infrastructure.Persistence.Repositories;

public sealed class NpgsqlPredictableIncomeRepository(INpgsqlConnectionFactory connectionFactory) : IPredictableIncomeRepository
{
    public async Task<IReadOnlyCollection<PredictableIncome>> ListAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var incomes = new List<PredictableIncome>();
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            "SELECT id, user_id, description, amount, frequency FROM predictable_incomes WHERE user_id = @userId ORDER BY description, id",
            connection);
        command.Parameters.AddWithValue("userId", userId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            incomes.Add(ReadIncome(reader));
        }

        return incomes;
    }

    public async Task UpsertAsync(
        Guid userId,
        PredictableIncome income,
        CancellationToken cancellationToken = default)
    {
        if (income.UserId != userId)
        {
            throw new InvalidOperationException("Predictable income ownership does not match the repository scope.");
        }

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            INSERT INTO predictable_incomes (id, user_id, description, amount, frequency)
            VALUES (@id, @userId, @description, @amount, @frequency)
            ON CONFLICT (id) DO UPDATE
            SET description = EXCLUDED.description,
                amount = EXCLUDED.amount,
                frequency = EXCLUDED.frequency
            WHERE predictable_incomes.user_id = @userId;
            """,
            connection);
        command.Parameters.AddWithValue("id", income.Id);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("description", income.Description);
        command.Parameters.AddWithValue("amount", income.Amount);
        command.Parameters.AddWithValue("frequency", income.Frequency);
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException("The predictable income could not be persisted in the requested owner scope.");
        }
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid incomeId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            "DELETE FROM predictable_incomes WHERE id = @id AND user_id = @userId",
            connection);
        command.Parameters.AddWithValue("id", incomeId);
        command.Parameters.AddWithValue("userId", userId);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private NpgsqlCommand CreateCommand(string sql, NpgsqlConnection connection)
        => new(sql, connection) { CommandTimeout = connectionFactory.CommandTimeoutSeconds };

    private static PredictableIncome ReadIncome(NpgsqlDataReader reader) => new(
        reader.GetGuid(0),
        reader.GetGuid(1),
        reader.GetString(2),
        reader.GetDecimal(3),
        reader.GetString(4));
}
