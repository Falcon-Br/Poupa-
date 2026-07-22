using System.Text.Json;
using Npgsql;
using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Budgets;
using PoupaPlus.Application.Categories;
using PoupaPlus.Application.Goals;
using PoupaPlus.Application.Households;
using PoupaPlus.Application.PredictableIncomes;
using PoupaPlus.Application.Sync;
using PoupaPlus.Application.Transactions;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Infrastructure.Persistence;
using PoupaPlus.Infrastructure.Persistence.Repositories;
using PoupaPlus.Infrastructure.Time;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class NpgsqlSyncCompositionTests(PostgresFixture database) : IAsyncLifetime
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _categoryId = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await database.ResetAsync();
        await database.ExecuteAsync(
            """
            INSERT INTO users (id, name, email) VALUES (@userId, 'Sync Owner', @email);
            INSERT INTO categories (id, user_id, name, color) VALUES (@categoryId, @userId, 'Casa', '#176b5b');
            CREATE TABLE IF NOT EXISTS budgets (
                id uuid PRIMARY KEY,
                user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                category_id uuid NOT NULL REFERENCES categories(id) ON DELETE CASCADE,
                name text NOT NULL,
                color text NOT NULL,
                budget_kind text NOT NULL CHECK (budget_kind IN ('income', 'expense')),
                monthly_amount numeric(14, 2) NOT NULL CHECK (monthly_amount > 0),
                limit_amount numeric(14, 2) NOT NULL CHECK (limit_amount > 0),
                allocation_mode text NOT NULL CHECK (allocation_mode IN ('percentage', 'fixed', 'preset')),
                allocation_value numeric(14, 2) NOT NULL CHECK (allocation_value > 0),
                preset text NOT NULL,
                is_automatic boolean NOT NULL,
                period text NOT NULL DEFAULT 'monthly',
                created_at timestamptz NOT NULL DEFAULT now()
            );
            """,
            new NpgsqlParameter("userId", _userId),
            new NpgsqlParameter("email", $"{_userId:N}@example.test"),
            new NpgsqlParameter("categoryId", _categoryId));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task PushSyncBatch_ReusesAStoredReceiptWithoutApplyingTheMutationTwice()
    {
        var processor = CreateProcessor();
        var queueItemId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var forgedUserId = Guid.NewGuid();
        var command = new PushSyncBatchCommand(
        [
            new SyncMutationCommand(
                queueItemId,
                "category",
                categoryId,
                "create",
                JsonSerializer.SerializeToElement(new
                {
                    id = categoryId,
                    userId = forgedUserId,
                    name = "Viagem",
                    color = "#123456",
                    householdId = (Guid?)null
                }))
        ]);

        var first = await processor.ExecuteAsync(command);
        var retry = await processor.ExecuteAsync(command);

        Assert.Equal("synced", first.Results.Single().Status);
        Assert.Equal("synced", retry.Results.Single().Status);
        Assert.Equal(1L, await database.ScalarAsync<long>(
            "SELECT COUNT(*) FROM categories WHERE id = @id AND user_id = @userId",
            new NpgsqlParameter("id", categoryId),
            new NpgsqlParameter("userId", _userId)));
        Assert.Equal(0L, await database.ScalarAsync<long>(
            "SELECT COUNT(*) FROM categories WHERE id = @id AND user_id = @userId",
            new NpgsqlParameter("id", categoryId),
            new NpgsqlParameter("userId", forgedUserId)));
    }

    [Fact]
    public async Task PushSyncBatch_UpdatesAnOwnedCategory()
    {
        var result = await CreateProcessor().ExecuteAsync(new PushSyncBatchCommand(
        [
            new SyncMutationCommand(
                Guid.NewGuid(),
                "category",
                _categoryId,
                "update",
                JsonSerializer.SerializeToElement(new
                {
                    id = _categoryId,
                    name = "Moradia",
                    color = "#123456",
                    householdId = (Guid?)null
                }))
        ]));

        Assert.Equal("synced", result.Results.Single().Status);
        Assert.Equal("Moradia", await database.ScalarAsync<string>(
            "SELECT name FROM categories WHERE id = @id AND user_id = @userId",
            new NpgsqlParameter("id", _categoryId),
            new NpgsqlParameter("userId", _userId)));
    }

    [Fact]
    public async Task PushSyncBatch_DeletesAnUnusedCategoryIdempotently()
    {
        var processor = CreateProcessor();
        var first = await processor.ExecuteAsync(new PushSyncBatchCommand(
        [
            new SyncMutationCommand(
                Guid.NewGuid(),
                "category",
                _categoryId,
                "delete",
                JsonSerializer.SerializeToElement(new { }))
        ]));
        var retryWithAnotherQueueItem = await processor.ExecuteAsync(new PushSyncBatchCommand(
        [
            new SyncMutationCommand(
                Guid.NewGuid(),
                "category",
                _categoryId,
                "delete",
                JsonSerializer.SerializeToElement(new { }))
        ]));

        Assert.Equal("synced", first.Results.Single().Status);
        Assert.Equal("synced", retryWithAnotherQueueItem.Results.Single().Status);
        Assert.Equal(0L, await database.ScalarAsync<long>(
            "SELECT COUNT(*) FROM categories WHERE id = @id AND user_id = @userId",
            new NpgsqlParameter("id", _categoryId),
            new NpgsqlParameter("userId", _userId)));
    }
    [Fact]
    public async Task PushSyncBatch_ReturnsAndStoresASanitizedUnsupportedOperationFailure()
    {
        var queueItemId = Guid.NewGuid();
        var result = await CreateProcessor().ExecuteAsync(new PushSyncBatchCommand(
        [
            new SyncMutationCommand(
                queueItemId,
                "predictable_income",
                _categoryId,
                "delete",
                JsonSerializer.SerializeToElement(new { }))
        ]));

        Assert.Equal("failed", result.Results.Single().Status);
        Assert.Contains("ainda não suportada", result.Results.Single().Message);
        Assert.Equal("failed", await database.ScalarAsync<string>(
            "SELECT status FROM sync_queue WHERE id = @id AND user_id = @userId",
            new NpgsqlParameter("id", queueItemId),
            new NpgsqlParameter("userId", _userId)));
    }

    [Fact]
    public async Task BudgetRepository_RoundTripsAndScopesByOwner()
    {
        var repository = new NpgsqlBudgetRepository(CreateFactory());
        var budget = new Budget(
            Guid.NewGuid(),
            _userId,
            _categoryId,
            "Casa",
            "#176b5b",
            BudgetKind.Expense,
            1_500m,
            1_500m,
            "fixed",
            1_500m,
            "custom",
            false,
            DateTimeOffset.UtcNow);

        await repository.UpsertAsync(_userId, budget);

        var persisted = Assert.Single(await repository.ListAsync(_userId));
        Assert.Equal(budget with { CreatedAt = persisted.CreatedAt }, persisted);
        Assert.True(await repository.DeleteAsync(_userId, budget.Id));
    }

    private PushSyncBatch CreateProcessor()
    {
        var factory = CreateFactory();
        var clock = new SystemClock();
        var currentUser = new CurrentUserStub(_userId);
        var householdRepository = new NpgsqlHouseholdRepository(factory);
        var transactionRepository = new NpgsqlTransactionRepository(factory);
        var goalRepository = new NpgsqlGoalRepository(factory);
        var budgetRepository = new NpgsqlBudgetRepository(factory);
        var categoryRepository = new NpgsqlCategoryRepository(factory);
        return new PushSyncBatch(
            new NpgsqlSyncRepository(factory),
            transactionRepository,
            goalRepository,
            budgetRepository,
            new CreateHousehold(householdRepository, clock, currentUser),
            new CreateHouseholdMember(householdRepository, clock, currentUser),
            new CreateCategory(categoryRepository, currentUser),
            new UpdateCategory(categoryRepository, currentUser),
            new DeleteCategory(categoryRepository, currentUser),
            new CreateTransaction(transactionRepository, clock, currentUser),
            new CreateGoal(goalRepository, currentUser),
            new UpsertBudget(budgetRepository, clock, currentUser),
            new CreatePredictableIncome(new NpgsqlPredictableIncomeRepository(factory), currentUser),
            clock,
            currentUser);
    }

    private NpgsqlConnectionFactory CreateFactory() => new(new DatabaseOptions
    {
        ConnectionString = database.ConnectionString,
        CommandTimeoutSeconds = 10
    });

    private sealed class CurrentUserStub(Guid userId) : ICurrentUser
    {
        public bool IsAuthenticated => true;

        public Guid UserId { get; } = userId;
    }
}
