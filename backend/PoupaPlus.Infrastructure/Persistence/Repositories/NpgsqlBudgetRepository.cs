using Npgsql;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Infrastructure.Persistence.Repositories;

public sealed class NpgsqlBudgetRepository(INpgsqlConnectionFactory connectionFactory) : IBudgetRepository
{
    public async Task<IReadOnlyCollection<Budget>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var budgets = new List<Budget>();
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            SELECT id, user_id, category_id, name, color, budget_kind, monthly_amount,
                   limit_amount, allocation_mode, allocation_value, preset, is_automatic, created_at
            FROM budgets WHERE user_id = @userId ORDER BY name, id;
            """,
            connection);
        command.Parameters.AddWithValue("userId", userId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            budgets.Add(ReadBudget(reader));
        }

        return budgets;
    }

    public async Task UpsertAsync(Guid userId, Budget budget, CancellationToken cancellationToken = default)
    {
        if (budget.UserId != userId)
        {
            throw new InvalidOperationException("Budget ownership does not match the repository scope.");
        }

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            INSERT INTO budgets (
                id, user_id, category_id, name, color, budget_kind, monthly_amount,
                limit_amount, allocation_mode, allocation_value, preset, is_automatic)
            VALUES (
                @id, @userId, @categoryId, @name, @color, @budgetKind, @monthlyAmount,
                @limitAmount, @allocationMode, @allocationValue, @preset, @isAutomatic)
            ON CONFLICT (id) DO UPDATE
            SET category_id = EXCLUDED.category_id,
                name = EXCLUDED.name,
                color = EXCLUDED.color,
                budget_kind = EXCLUDED.budget_kind,
                monthly_amount = EXCLUDED.monthly_amount,
                limit_amount = EXCLUDED.limit_amount,
                allocation_mode = EXCLUDED.allocation_mode,
                allocation_value = EXCLUDED.allocation_value,
                preset = EXCLUDED.preset,
                is_automatic = EXCLUDED.is_automatic
            WHERE budgets.user_id = @userId;
            """,
            connection);
        command.Parameters.AddWithValue("id", budget.Id);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("categoryId", budget.CategoryId);
        command.Parameters.AddWithValue("name", budget.Name);
        command.Parameters.AddWithValue("color", budget.Color);
        command.Parameters.AddWithValue("budgetKind", budget.Kind == BudgetKind.Income ? "income" : "expense");
        command.Parameters.AddWithValue("monthlyAmount", budget.MonthlyAmount);
        command.Parameters.AddWithValue("limitAmount", budget.LimitAmount);
        command.Parameters.AddWithValue("allocationMode", budget.AllocationMode);
        command.Parameters.AddWithValue("allocationValue", budget.AllocationValue);
        command.Parameters.AddWithValue("preset", budget.Preset);
        command.Parameters.AddWithValue("isAutomatic", budget.IsAutomatic);
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException("The budget could not be persisted in the requested owner scope.");
        }
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid budgetId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand("DELETE FROM budgets WHERE id = @id AND user_id = @userId", connection);
        command.Parameters.AddWithValue("id", budgetId);
        command.Parameters.AddWithValue("userId", userId);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private NpgsqlCommand CreateCommand(string sql, NpgsqlConnection connection)
        => new(sql, connection) { CommandTimeout = connectionFactory.CommandTimeoutSeconds };

    private static Budget ReadBudget(NpgsqlDataReader reader) => new(
        reader.GetGuid(0),
        reader.GetGuid(1),
        reader.GetGuid(2),
        reader.GetString(3),
        reader.GetString(4),
        reader.GetString(5) == "income" ? BudgetKind.Income : BudgetKind.Expense,
        reader.GetDecimal(6),
        reader.GetDecimal(7),
        reader.GetString(8),
        reader.GetDecimal(9),
        reader.GetString(10),
        reader.GetBoolean(11),
        reader.GetFieldValue<DateTimeOffset>(12));
}
