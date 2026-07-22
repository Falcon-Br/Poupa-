using Npgsql;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Infrastructure.Persistence.Repositories;

public sealed class NpgsqlCategoryRepository(INpgsqlConnectionFactory connectionFactory) : ICategoryRepository
{
    public async Task<IReadOnlyCollection<Category>> ListAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await EnsureDefaultCategoriesAsync(userId, connection, cancellationToken);

        var categories = new List<Category>();
        await using var command = CreateCommand(
            "SELECT id, user_id, name, color, household_id FROM categories WHERE user_id = @userId ORDER BY name, id",
            connection);
        command.Parameters.AddWithValue("userId", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            categories.Add(ReadCategory(reader));
        }

        return categories;
    }

    public async Task<Category?> FindAsync(
        Guid userId,
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            "SELECT id, user_id, name, color, household_id FROM categories WHERE id = @categoryId AND user_id = @userId",
            connection);
        command.Parameters.AddWithValue("categoryId", categoryId);
        command.Parameters.AddWithValue("userId", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadCategory(reader) : null;
    }

    public async Task UpsertAsync(
        Guid userId,
        Category category,
        CancellationToken cancellationToken = default)
    {
        if (category.UserId != userId)
        {
            throw new InvalidOperationException("Category ownership does not match the repository scope.");
        }

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            INSERT INTO categories (id, user_id, name, color, household_id)
            VALUES (@id, @userId, @name, @color, @householdId)
            ON CONFLICT (id) DO UPDATE
            SET name = EXCLUDED.name,
                color = EXCLUDED.color,
                household_id = EXCLUDED.household_id
            WHERE categories.user_id = @userId;
            """,
            connection);
        command.Parameters.AddWithValue("id", category.Id);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("name", category.Name);
        command.Parameters.AddWithValue("color", category.Color);
        command.Parameters.AddWithValue("householdId", (object?)category.HouseholdId ?? DBNull.Value);
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException("The category could not be persisted in the requested owner scope.");
        }
    }

    public async Task<bool> UpdateAsync(
        Guid userId,
        Category category,
        CancellationToken cancellationToken = default)
    {
        if (category.UserId != userId)
        {
            throw new InvalidOperationException("Category ownership does not match the repository scope.");
        }

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            UPDATE categories
            SET name = @name,
                color = @color
            WHERE id = @categoryId
              AND user_id = @userId;
            """,
            connection);
        command.Parameters.AddWithValue("categoryId", category.Id);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("name", category.Name);
        command.Parameters.AddWithValue("color", category.Color);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<CategoryDeleteResult> DeleteAsync(
        Guid userId,
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await using var lockCommand = CreateCommand(
            "SELECT 1 FROM categories WHERE id = @categoryId AND user_id = @userId FOR UPDATE",
            connection,
            transaction);
        lockCommand.Parameters.AddWithValue("categoryId", categoryId);
        lockCommand.Parameters.AddWithValue("userId", userId);
        if (await lockCommand.ExecuteScalarAsync(cancellationToken) is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return CategoryDeleteResult.NotFound;
        }

        await using var usageCommand = CreateCommand(
            """
            SELECT EXISTS (
                SELECT 1 FROM transactions
                WHERE category_id = @categoryId AND user_id = @userId
                UNION ALL
                SELECT 1 FROM budgets
                WHERE category_id = @categoryId AND user_id = @userId);
            """,
            connection,
            transaction);
        usageCommand.Parameters.AddWithValue("categoryId", categoryId);
        usageCommand.Parameters.AddWithValue("userId", userId);
        if ((bool)(await usageCommand.ExecuteScalarAsync(cancellationToken))!)
        {
            await transaction.RollbackAsync(cancellationToken);
            return CategoryDeleteResult.InUse;
        }

        await using var deleteCommand = CreateCommand(
            "DELETE FROM categories WHERE id = @categoryId AND user_id = @userId",
            connection,
            transaction);
        deleteCommand.Parameters.AddWithValue("categoryId", categoryId);
        deleteCommand.Parameters.AddWithValue("userId", userId);
        var deleted = await deleteCommand.ExecuteNonQueryAsync(cancellationToken) == 1;
        await transaction.CommitAsync(cancellationToken);
        return deleted ? CategoryDeleteResult.Deleted : CategoryDeleteResult.NotFound;
    }

    private async Task EnsureDefaultCategoriesAsync(
        Guid userId,
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        await using var command = CreateCommand(
            """
            INSERT INTO categories (id, user_id, name, color, template_code)
            SELECT gen_random_uuid(), @userId, templates.name, templates.color, templates.code
            FROM default_category_templates templates
            WHERE templates.is_active
              AND NOT EXISTS (
                  SELECT 1
                  FROM categories existing
                  WHERE existing.user_id = @userId
                    AND existing.template_code = templates.code)
            ON CONFLICT DO NOTHING;
            """,
            connection);
        command.Parameters.AddWithValue("userId", userId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private NpgsqlCommand CreateCommand(
        string sql,
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction = null)
    {
        return new NpgsqlCommand(sql, connection, transaction)
        {
            CommandTimeout = connectionFactory.CommandTimeoutSeconds
        };
    }

    private static Category ReadCategory(NpgsqlDataReader reader) => new(
        reader.GetGuid(0),
        reader.GetGuid(1),
        reader.GetString(2),
        reader.GetString(3),
        reader.IsDBNull(4) ? null : reader.GetGuid(4));
}
