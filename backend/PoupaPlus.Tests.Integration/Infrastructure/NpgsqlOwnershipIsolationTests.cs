using Npgsql;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Domain.Sync;
using PoupaPlus.Infrastructure.Persistence;
using PoupaPlus.Infrastructure.Persistence.Repositories;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class NpgsqlOwnershipIsolationTests(PostgresFixture database) : IAsyncLifetime
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _otherUserId = Guid.NewGuid();
    private readonly Guid _categoryId = Guid.NewGuid();
    private readonly Guid _otherCategoryId = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await database.ResetAsync();
        await database.ExecuteAsync(
            """
            INSERT INTO users (id, name, email) VALUES
                (@userId, 'Owner', @email),
                (@otherUserId, 'Other owner', @otherEmail);
            INSERT INTO categories (id, user_id, name, color) VALUES
                (@categoryId, @userId, 'Casa', '#176b5b'),
                (@otherCategoryId, @otherUserId, 'Foreign category', '#111111');
            """,
            new NpgsqlParameter("userId", _userId),
            new NpgsqlParameter("email", $"{_userId:N}@example.test"),
            new NpgsqlParameter("otherUserId", _otherUserId),
            new NpgsqlParameter("otherEmail", $"{_otherUserId:N}@example.test"),
            new NpgsqlParameter("categoryId", _categoryId),
            new NpgsqlParameter("otherCategoryId", _otherCategoryId));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Upserts_WithForeignIdentifiers_DoNotMutateTheOtherOwnersResources()
    {
        var factory = CreateFactory();
        var categories = new NpgsqlCategoryRepository(factory);
        var goals = new NpgsqlGoalRepository(factory);
        var budgets = new NpgsqlBudgetRepository(factory);
        var incomes = new NpgsqlPredictableIncomeRepository(factory);
        var transactions = new NpgsqlTransactionRepository(factory);
        var sync = new NpgsqlSyncRepository(factory);
        var goalId = Guid.NewGuid();
        var budgetId = Guid.NewGuid();
        var incomeId = Guid.NewGuid();
        var transactionId = Guid.NewGuid();
        var queueItemId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var foreignGoal = new Goal(goalId, _otherUserId, GoalKind.Saving, "Foreign goal", 1_000m, 100m);
        var foreignBudget = NewBudget(budgetId, _otherUserId, _otherCategoryId, "Foreign budget", now);
        var foreignIncome = new PredictableIncome(incomeId, _otherUserId, "Foreign income", 5_000m, "monthly");
        var foreignTransaction = NewTransaction(transactionId, _otherUserId, _otherCategoryId, "Foreign transaction", now);
        var foreignReceipt = new SyncReceipt(_otherUserId, queueItemId, SyncReceiptStatus.Synced, null, now);
        await goals.UpsertAsync(_otherUserId, foreignGoal);
        await budgets.UpsertAsync(_otherUserId, foreignBudget);
        await incomes.UpsertAsync(_otherUserId, foreignIncome);
        await transactions.UpsertAsync(_otherUserId, foreignTransaction);
        await sync.SaveReceiptAsync(foreignReceipt, "transaction", transactionId, "create");

        await Assert.ThrowsAsync<InvalidOperationException>(() => categories.UpsertAsync(
            _userId,
            new Category(_otherCategoryId, _userId, "Forged category", "#ffffff")));
        await Assert.ThrowsAsync<InvalidOperationException>(() => goals.UpsertAsync(
            _userId,
            foreignGoal with { UserId = _userId, Name = "Forged goal" }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => budgets.UpsertAsync(
            _userId,
            NewBudget(budgetId, _userId, _categoryId, "Forged budget", now)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => incomes.UpsertAsync(
            _userId,
            foreignIncome with { UserId = _userId, Description = "Forged income" }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => transactions.UpsertAsync(
            _userId,
            NewTransaction(transactionId, _userId, _categoryId, "Forged transaction", now)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => sync.SaveReceiptAsync(
            new SyncReceipt(_userId, queueItemId, SyncReceiptStatus.Failed, null, now),
            "transaction",
            transactionId,
            "update"));

        Assert.Equal("Foreign category", (await categories.FindAsync(_otherUserId, _otherCategoryId))!.Name);
        Assert.Equal("Foreign goal", Assert.Single(await goals.ListAsync(_otherUserId)).Name);
        Assert.Equal("Foreign budget", Assert.Single(await budgets.ListAsync(_otherUserId)).Name);
        Assert.Equal("Foreign income", Assert.Single(await incomes.ListAsync(_otherUserId)).Description);
        Assert.Equal("Foreign transaction", (await transactions.FindAsync(_otherUserId, transactionId))!.Description);
        Assert.Equal(SyncReceiptStatus.Synced, (await sync.FindReceiptAsync(_otherUserId, queueItemId))!.Status);
    }

    [Fact]
    public async Task Deletes_WithForeignIdentifiers_AreIndistinguishableFromMissingResources()
    {
        var factory = CreateFactory();
        var categories = new NpgsqlCategoryRepository(factory);
        var goals = new NpgsqlGoalRepository(factory);
        var budgets = new NpgsqlBudgetRepository(factory);
        var incomes = new NpgsqlPredictableIncomeRepository(factory);
        var transactions = new NpgsqlTransactionRepository(factory);
        var goalId = Guid.NewGuid();
        var budgetId = Guid.NewGuid();
        var incomeId = Guid.NewGuid();
        var transactionId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        await goals.UpsertAsync(_otherUserId, new Goal(goalId, _otherUserId, GoalKind.Saving, "Goal", 1_000m, 100m));
        await budgets.UpsertAsync(_otherUserId, NewBudget(budgetId, _otherUserId, _otherCategoryId, "Budget", now));
        await incomes.UpsertAsync(_otherUserId, new PredictableIncome(incomeId, _otherUserId, "Income", 5_000m, "monthly"));
        await transactions.UpsertAsync(
            _otherUserId,
            NewTransaction(transactionId, _otherUserId, _otherCategoryId, "Transaction", now));

        Assert.Equal(CategoryDeleteResult.NotFound, await categories.DeleteAsync(_userId, _otherCategoryId));
        Assert.False(await goals.DeleteAsync(_userId, goalId));
        Assert.False(await budgets.DeleteAsync(_userId, budgetId));
        Assert.False(await incomes.DeleteAsync(_userId, incomeId));
        Assert.Equal(0, await transactions.DeleteAsync(_userId, [transactionId]));

        Assert.NotNull(await categories.FindAsync(_otherUserId, _otherCategoryId));
        Assert.Single(await goals.ListAsync(_otherUserId));
        Assert.Single(await budgets.ListAsync(_otherUserId));
        Assert.Single(await incomes.ListAsync(_otherUserId));
        Assert.NotNull(await transactions.FindAsync(_otherUserId, transactionId));
    }

    private static Budget NewBudget(
        Guid id,
        Guid userId,
        Guid categoryId,
        string name,
        DateTimeOffset createdAt)
        => new(
            id,
            userId,
            categoryId,
            name,
            "#176b5b",
            BudgetKind.Expense,
            1_000m,
            1_000m,
            "fixed",
            1_000m,
            "custom",
            false,
            createdAt);

    private static TransactionRecord NewTransaction(
        Guid id,
        Guid userId,
        Guid categoryId,
        string description,
        DateTimeOffset createdAt)
        => new(
            id,
            userId,
            TransactionKind.VariableExpense,
            description,
            100m,
            categoryId,
            new DateOnly(2026, 7, 20),
            createdAt);

    private NpgsqlConnectionFactory CreateFactory() => new(new DatabaseOptions
    {
        ConnectionString = database.ConnectionString,
        CommandTimeoutSeconds = 10
    });
}
