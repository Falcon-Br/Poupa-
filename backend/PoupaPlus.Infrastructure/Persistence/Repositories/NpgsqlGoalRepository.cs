using Npgsql;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Infrastructure.Persistence.Repositories;

public sealed class NpgsqlGoalRepository(INpgsqlConnectionFactory connectionFactory) : IGoalRepository
{
    public async Task<IReadOnlyCollection<Goal>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var goals = new List<Goal>();
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            "SELECT id, user_id, kind, name, target_amount, current_amount, household_id FROM goals WHERE user_id = @userId ORDER BY name, id",
            connection);
        command.Parameters.AddWithValue("userId", userId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            goals.Add(ReadGoal(reader));
        }

        return goals;
    }

    public async Task UpsertAsync(Guid userId, Goal goal, CancellationToken cancellationToken = default)
    {
        if (goal.UserId != userId)
        {
            throw new InvalidOperationException("Goal ownership does not match the repository scope.");
        }

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            INSERT INTO goals (id, user_id, kind, name, target_amount, current_amount, household_id)
            VALUES (@id, @userId, @kind, @name, @targetAmount, @currentAmount, @householdId)
            ON CONFLICT (id) DO UPDATE
            SET kind = EXCLUDED.kind,
                name = EXCLUDED.name,
                target_amount = EXCLUDED.target_amount,
                current_amount = EXCLUDED.current_amount,
                household_id = EXCLUDED.household_id
            WHERE goals.user_id = @userId;
            """,
            connection);
        command.Parameters.AddWithValue("id", goal.Id);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("kind", goal.Kind == GoalKind.Debt ? "debt" : "saving");
        command.Parameters.AddWithValue("name", goal.Name);
        command.Parameters.AddWithValue("targetAmount", goal.TargetAmount);
        command.Parameters.AddWithValue("currentAmount", goal.CurrentAmount);
        command.Parameters.AddWithValue("householdId", (object?)goal.HouseholdId ?? DBNull.Value);
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException("The goal could not be persisted in the requested owner scope.");
        }
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid goalId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand("DELETE FROM goals WHERE id = @id AND user_id = @userId", connection);
        command.Parameters.AddWithValue("id", goalId);
        command.Parameters.AddWithValue("userId", userId);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private NpgsqlCommand CreateCommand(string sql, NpgsqlConnection connection)
        => new(sql, connection) { CommandTimeout = connectionFactory.CommandTimeoutSeconds };

    private static Goal ReadGoal(NpgsqlDataReader reader) => new(
        reader.GetGuid(0),
        reader.GetGuid(1),
        reader.GetString(2) == "debt" ? GoalKind.Debt : GoalKind.Saving,
        reader.GetString(3),
        reader.GetDecimal(4),
        reader.GetDecimal(5),
        reader.IsDBNull(6) ? null : reader.GetGuid(6));
}
