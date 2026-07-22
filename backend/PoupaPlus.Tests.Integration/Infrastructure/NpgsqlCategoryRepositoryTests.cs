using Npgsql;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Infrastructure.Persistence;
using PoupaPlus.Infrastructure.Persistence.Repositories;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class NpgsqlCategoryRepositoryTests(PostgresFixture database) : IAsyncLifetime
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _otherUserId = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await database.ResetAsync();
        await database.ExecuteAsync(
            "INSERT INTO users (id, name, email) VALUES (@id, 'Category Owner', @email), (@otherId, 'Other Owner', @otherEmail)",
            new NpgsqlParameter("id", _userId),
            new NpgsqlParameter("email", $"{_userId:N}@example.test"),
            new NpgsqlParameter("otherId", _otherUserId),
            new NpgsqlParameter("otherEmail", $"{_otherUserId:N}@example.test"));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ListAsync_SeedsAndReturnsTheAuthoritativeDefaults()
    {
        var repository = CreateRepository();

        var categories = await repository.ListAsync(_userId);

        Assert.Equal(20, categories.Count);
        Assert.Contains(categories, category => category.Name == "Moradia");
        Assert.Contains(categories, category => category.Name == "Alimentação");
        Assert.Contains(categories, category => category.Name == "Saúde");
        Assert.Contains(categories, category => category.Name == "Revisar depois");
        Assert.All(categories, category => Assert.Equal(_userId, category.UserId));
    }

    [Fact]
    public async Task UpsertAndFind_AreConstrainedByOwner()
    {
        var repository = CreateRepository();
        var category = new Category(Guid.NewGuid(), _userId, "Viagem", "#123456");

        await repository.UpsertAsync(_userId, category);

        Assert.Equal(category, await repository.FindAsync(_userId, category.Id));
        Assert.Null(await repository.FindAsync(_otherUserId, category.Id));
    }

    [Fact]
    public async Task UpdateAsync_ChangesOnlyAnExistingOwnerScopedCategory()
    {
        var repository = CreateRepository();
        var category = new Category(Guid.NewGuid(), _userId, "Casa", "#111111");
        await repository.UpsertAsync(_userId, category);

        Assert.True(await repository.UpdateAsync(
            _userId,
            category with { Name = "Moradia", Color = "#176b5b" }));
        Assert.False(await repository.UpdateAsync(
            _otherUserId,
            category with { UserId = _otherUserId, Name = "Forjada" }));

        var persisted = await repository.FindAsync(_userId, category.Id);
        Assert.Equal("Moradia", persisted!.Name);
        Assert.Equal("#176b5b", persisted.Color);
    }
    [Fact]
    public async Task Upsert_RejectsAMismatchedOwnerBeforeOpeningSqlScope()
    {
        var repository = CreateRepository();
        var category = new Category(Guid.NewGuid(), _otherUserId, "Viagem", "#123456");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.UpsertAsync(_userId, category));
    }

    [Fact]
    public async Task DeleteAsync_DeletesAnUnusedOwnerScopedCategory()
    {
        var repository = CreateRepository();
        var category = new Category(Guid.NewGuid(), _userId, "Viagem", "#123456");
        await repository.UpsertAsync(_userId, category);

        var result = await repository.DeleteAsync(_userId, category.Id);

        Assert.Equal(CategoryDeleteResult.Deleted, result);
        Assert.Null(await repository.FindAsync(_userId, category.Id));
    }

    [Fact]
    public async Task DeleteAsync_BlocksAReferencedCategoryWithoutChangingFinancialData()
    {
        var repository = CreateRepository();
        var category = new Category(Guid.NewGuid(), _userId, "Moradia", "#176b5b");
        var transactionId = Guid.NewGuid();
        var budgetId = Guid.NewGuid();
        await repository.UpsertAsync(_userId, category);
        await database.ExecuteAsync(
            """
            INSERT INTO transactions
                (id, user_id, kind, description, amount, category_id, occurred_at)
            VALUES
                (@transactionId, @userId, 'fixed_expense', 'Aluguel', 1000, @categoryId, DATE '2026-07-22');
            INSERT INTO budgets
                (id, user_id, category_id, name, color, budget_kind, monthly_amount, limit_amount, allocation_mode, allocation_value, preset, is_automatic)
            VALUES
                (@budgetId, @userId, @categoryId, 'Moradia', '#176b5b', 'expense', 1000, 1000, 'fixed', 1000, 'custom', false);
            """,
            new NpgsqlParameter("transactionId", transactionId),
            new NpgsqlParameter("budgetId", budgetId),
            new NpgsqlParameter("userId", _userId),
            new NpgsqlParameter("categoryId", category.Id));

        var result = await repository.DeleteAsync(_userId, category.Id);

        Assert.Equal(CategoryDeleteResult.InUse, result);
        Assert.NotNull(await repository.FindAsync(_userId, category.Id));
        Assert.Equal(1, await database.ScalarAsync<int>(
            "SELECT count(*) FROM transactions WHERE id = @id AND category_id = @categoryId",
            new NpgsqlParameter("id", transactionId),
            new NpgsqlParameter("categoryId", category.Id)));
        Assert.Equal(1, await database.ScalarAsync<int>(
            "SELECT count(*) FROM budgets WHERE id = @id AND category_id = @categoryId",
            new NpgsqlParameter("id", budgetId),
            new NpgsqlParameter("categoryId", category.Id)));
    }
    private NpgsqlCategoryRepository CreateRepository()
    {
        return new NpgsqlCategoryRepository(new NpgsqlConnectionFactory(new DatabaseOptions
        {
            ConnectionString = database.ConnectionString,
            CommandTimeoutSeconds = 10
        }));
    }
}
