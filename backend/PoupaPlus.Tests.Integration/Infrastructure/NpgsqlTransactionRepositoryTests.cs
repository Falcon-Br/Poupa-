using Npgsql;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Infrastructure.Persistence;
using PoupaPlus.Infrastructure.Persistence.Queries;
using PoupaPlus.Infrastructure.Persistence.Repositories;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class NpgsqlTransactionRepositoryTests(PostgresFixture database) : IAsyncLifetime
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _otherUserId = Guid.NewGuid();
    private readonly Guid _categoryId = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await database.ResetAsync();
        await database.ExecuteAsync(
            """
            INSERT INTO users (id, name, email) VALUES
                (@id, 'Transaction Owner', @email),
                (@otherId, 'Other Owner', @otherEmail);
            INSERT INTO categories (id, user_id, name, color)
            VALUES (@categoryId, @id, 'Casa', '#176b5b');
            """,
            new NpgsqlParameter("id", _userId),
            new NpgsqlParameter("email", $"{_userId:N}@example.test"),
            new NpgsqlParameter("otherId", _otherUserId),
            new NpgsqlParameter("otherEmail", $"{_otherUserId:N}@example.test"),
            new NpgsqlParameter("categoryId", _categoryId));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Repository_RoundTripsFiltersAndScopesTransactions()
    {
        var repository = CreateRepository();
        var julyIncome = NewTransaction(
            TransactionKind.Income,
            5_000m,
            new DateOnly(2026, 7, 1),
            "Folha mensal");
        var julyExpense = NewTransaction(TransactionKind.FixedExpense, 1_000m, new DateOnly(2026, 7, 2));
        var juneExpense = NewTransaction(TransactionKind.VariableExpense, 100m, new DateOnly(2026, 6, 30));
        var persisted = await repository.UpsertManyAsync(_userId, [julyIncome, julyExpense, juneExpense]);
        var persistedIncome = persisted.Single(item => item.Id == julyIncome.Id);

        var july = await repository.ListAsync(
            _userId,
            new TransactionQuery(new DateOnly(2026, 7, 1), new DateOnly(2026, 8, 1), 0, 10));

        Assert.Equal(2, await repository.CountAsync(_userId, new DateOnly(2026, 7, 1), new DateOnly(2026, 8, 1)));
        Assert.Equal([julyExpense.Id, julyIncome.Id], july.Select(item => item.Id));
        Assert.Empty(await repository.ListAsync(_otherUserId, new TransactionQuery(null, null, 0, 10)));
        Assert.Equal(persistedIncome, await repository.FindAsync(_userId, julyIncome.Id));
        Assert.Equal("Folha mensal", persistedIncome.Details);
        Assert.Null(await repository.FindAsync(_otherUserId, julyIncome.Id));
    }

    [Fact]
    public async Task BulkUpsert_RejectsMixedOwnershipWithoutPartialWrites()
    {
        var repository = CreateRepository();
        var valid = NewTransaction(TransactionKind.Income, 5_000m, new DateOnly(2026, 7, 1));
        var forged = valid with { Id = Guid.NewGuid(), UserId = _otherUserId };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.UpsertManyAsync(_userId, [valid, forged]));

        Assert.Equal(0, await repository.CountAsync(_userId, null, null));
    }

    [Fact]
    public async Task FinancialQueryService_AggregatesInPostgresWithinUserAndMonthScope()
    {
        var repository = CreateRepository();
        await repository.UpsertManyAsync(_userId,
        [
            NewTransaction(TransactionKind.Income, 5_000m, new DateOnly(2026, 7, 1)),
            NewTransaction(TransactionKind.FixedExpense, 1_000m, new DateOnly(2026, 7, 2)),
            NewTransaction(TransactionKind.VariableExpense, 250m, new DateOnly(2026, 7, 3)),
            NewTransaction(TransactionKind.VariableExpense, 999m, new DateOnly(2026, 6, 30))
        ]);
        var queries = new NpgsqlFinancialQueryService(CreateFactory());

        var summary = await queries.GetMonthlySummaryAsync(_userId, 2026, 7);
        var totals = await queries.GetExpenseTotalsAsync(_userId, 2026, 7);

        Assert.Equal(new MonthlySummary(5_000m, 1_250m, 3_750m), summary);
        Assert.Equal([new CategoryTotal(_categoryId, "Casa", "#176b5b", 1_250m)], totals);
    }

    private TransactionRecord NewTransaction(
        TransactionKind kind,
        decimal amount,
        DateOnly occurredAt,
        string? details = null)
        => new(
            Guid.NewGuid(),
            _userId,
            kind,
            kind.ToString(),
            amount,
            _categoryId,
            occurredAt,
            DateTimeOffset.UtcNow,
            details);

    private NpgsqlTransactionRepository CreateRepository() => new(CreateFactory());

    private NpgsqlConnectionFactory CreateFactory() => new(new DatabaseOptions
    {
        ConnectionString = database.ConnectionString,
        CommandTimeoutSeconds = 10
    });
}
