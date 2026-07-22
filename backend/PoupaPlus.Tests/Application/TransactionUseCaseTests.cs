using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Application.Transactions;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Tests.TestDoubles;

namespace PoupaPlus.Tests.Application;

public sealed class TransactionUseCaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ListTransactions_BoundsPaginationAndBuildsTheMonthScope()
    {
        var repository = new TransactionRepositoryStub { Count = 25 };
        var userId = Guid.NewGuid();
        var useCase = new ListTransactions(repository, new CurrentUserStub(userId));

        var result = await useCase.ExecuteAsync(new ListTransactionsQuery(
            99,
            10,
            2026,
            7));

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value.Page);
        Assert.Equal(3, result.Value.TotalPages);
        Assert.Equal(new DateOnly(2026, 7, 1), repository.Query!.From);
        Assert.Equal(new DateOnly(2026, 8, 1), repository.Query.To);
        Assert.Equal(20, repository.Query.Offset);
        Assert.Equal(10, repository.Query.Limit);
    }

    [Theory]
    [InlineData(2026, 13, "INVALID_MONTH")]
    [InlineData(0, 1, "INVALID_YEAR")]
    public async Task ListTransactions_RejectsInvalidCalendarInput(
        int year,
        int month,
        string expectedCode)
    {
        var result = await new ListTransactions(
                new TransactionRepositoryStub(),
                new CurrentUserStub(Guid.NewGuid()))
            .ExecuteAsync(new ListTransactionsQuery(1, 10, year, month));

        Assert.True(result.IsFailure);
        Assert.Equal(expectedCode, result.Error.Code);
    }

    [Fact]
    public async Task CreateTransaction_NormalizesAndReturnsThePersistedRecord()
    {
        var repository = new TransactionRepositoryStub();
        var userId = Guid.NewGuid();
        var useCase = new CreateTransaction(repository, new ClockStub(), new CurrentUserStub(userId));
        var command = new CreateTransactionCommand(
            null,
            TransactionKind.VariableExpense,
            "  Mercado  ",
            120m,
            null,
            new DateOnly(2026, 7, 15),
            "  Compra da semana  ");

        var result = await useCase.ExecuteAsync(command);

        Assert.True(result.IsSuccess);
        Assert.Equal("Mercado", result.Value.Description);
        Assert.Equal("Compra da semana", result.Value.Details);
        Assert.Equal(Now, result.Value.CreatedAt);
        Assert.Equal(userId, result.Value.UserId);
        Assert.Equal(result.Value, repository.Saved.Single());
    }

    [Fact]
    public async Task CreateTransaction_PreservesApplicableIncomeCategory()
    {
        var repository = new TransactionRepositoryStub();
        var owner = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var useCase = new CreateTransaction(repository, new ClockStub(), new CurrentUserStub(owner));

        var result = await useCase.ExecuteAsync(new CreateTransactionCommand(
            null,
            TransactionKind.FixedIncome,
            "Salário",
            5_000m,
            categoryId,
            new DateOnly(2026, 7, 1)));

        Assert.True(result.IsSuccess);
        Assert.Equal(categoryId, result.Value.CategoryId);
        Assert.Equal(categoryId, repository.Saved.Single().CategoryId);
    }

    [Fact]
    public async Task ImportStatement_UsesTheAuthenticatedOwnerAndOneBulkBoundary()
    {
        var repository = new TransactionRepositoryStub();
        var owner = Guid.NewGuid();
        var useCase = new ImportStatement(repository, new ClockStub(), new CurrentUserStub(owner));

        var result = await useCase.ExecuteAsync(new ImportStatementCommand(
        [
            new CreateTransactionCommand(null, TransactionKind.Income, "Salário", 5_000m, null, new DateOnly(2026, 7, 1), "  Folha mensal  "),
            new CreateTransactionCommand(null, TransactionKind.VariableExpense, "", 100m, null, new DateOnly(2026, 7, 2))
        ]));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.ImportedCount);
        Assert.Equal(1, repository.BulkCalls);
        Assert.All(repository.Saved, item => Assert.Equal(owner, item.UserId));
    }

    private sealed class ClockStub : IClock
    {
        public DateTimeOffset UtcNow => Now;
    }

    private sealed class TransactionRepositoryStub : ITransactionRepository
    {
        public int Count { get; init; }
        public TransactionQuery? Query { get; private set; }
        public List<TransactionRecord> Saved { get; } = [];
        public int BulkCalls { get; private set; }

        public Task<TransactionRecord?> FindAsync(Guid userId, Guid transactionId, CancellationToken cancellationToken = default)
            => Task.FromResult<TransactionRecord?>(null);

        public Task<IReadOnlyCollection<TransactionRecord>> ListAsync(Guid userId, TransactionQuery query, CancellationToken cancellationToken = default)
        {
            Query = query;
            return Task.FromResult<IReadOnlyCollection<TransactionRecord>>([]);
        }

        public Task<int> CountAsync(Guid userId, DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default)
            => Task.FromResult(Count);

        public Task<TransactionRecord> UpsertAsync(Guid userId, TransactionRecord transaction, CancellationToken cancellationToken = default)
        {
            Saved.Add(transaction);
            return Task.FromResult(transaction);
        }

        public Task<IReadOnlyCollection<TransactionRecord>> UpsertManyAsync(Guid userId, IReadOnlyCollection<TransactionRecord> transactions, CancellationToken cancellationToken = default)
        {
            BulkCalls++;
            Saved.AddRange(transactions);
            return Task.FromResult(transactions);
        }

        public Task<int> DeleteAsync(Guid userId, IReadOnlyCollection<Guid> transactionIds, CancellationToken cancellationToken = default)
            => Task.FromResult(transactionIds.Distinct().Count());
    }
}
