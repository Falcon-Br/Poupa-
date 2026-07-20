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

    public async Task<bool> DeleteAsync(
        Guid userId,
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            "DELETE FROM categories WHERE id = @categoryId AND user_id = @userId",
            connection);
        command.Parameters.AddWithValue("categoryId", categoryId);
        command.Parameters.AddWithValue("userId", userId);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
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

    private NpgsqlCommand CreateCommand(string sql, NpgsqlConnection connection)
    {
        return new NpgsqlCommand(sql, connection)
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
