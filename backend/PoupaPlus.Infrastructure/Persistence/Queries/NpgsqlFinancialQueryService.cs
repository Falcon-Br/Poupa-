using Npgsql;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Infrastructure.Persistence.Queries;

public sealed class NpgsqlFinancialQueryService(INpgsqlConnectionFactory connectionFactory) : IFinancialQueryService
{
    public async Task<MonthlySummary> GetMonthlySummaryAsync(
        Guid userId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var from = new DateOnly(year, month, 1);
        var to = from.AddMonths(1);
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            SELECT
                COALESCE(SUM(amount) FILTER (WHERE kind IN ('fixed_income', 'variable_income')), 0),
                COALESCE(SUM(amount) FILTER (WHERE kind IN ('fixed_expense', 'variable_expense')), 0)
            FROM transactions
            WHERE user_id = @userId AND occurred_at >= @from AND occurred_at < @to;
            """,
            connection);
        AddPeriodParameters(command, userId, from, to);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        var income = reader.GetDecimal(0);
        var expenses = reader.GetDecimal(1);
        return new MonthlySummary(income, expenses, income - expenses);
    }

    public async Task<IReadOnlyCollection<CategoryTotal>> GetExpenseTotalsAsync(
        Guid userId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var from = new DateOnly(year, month, 1);
        var to = from.AddMonths(1);
        var totals = new List<CategoryTotal>();
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            SELECT
                c.id,
                COALESCE(c.name, 'Sem categoria'),
                COALESCE(c.color, '#9ca3af'),
                SUM(t.amount)
            FROM transactions t
            LEFT JOIN categories c ON c.id = t.category_id AND c.user_id = t.user_id
            WHERE t.user_id = @userId
              AND t.occurred_at >= @from
              AND t.occurred_at < @to
              AND t.kind IN ('fixed_expense', 'variable_expense')
            GROUP BY c.id, c.name, c.color
            ORDER BY SUM(t.amount) DESC, c.id;
            """,
            connection);
        AddPeriodParameters(command, userId, from, to);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            totals.Add(new CategoryTotal(
                reader.IsDBNull(0) ? null : reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetDecimal(3)));
        }

        return totals;
    }

    private NpgsqlCommand CreateCommand(string sql, NpgsqlConnection connection)
        => new(sql, connection) { CommandTimeout = connectionFactory.CommandTimeoutSeconds };

    private static void AddPeriodParameters(
        NpgsqlCommand command,
        Guid userId,
        DateOnly from,
        DateOnly to)
    {
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("from", from);
        command.Parameters.AddWithValue("to", to);
    }
}
