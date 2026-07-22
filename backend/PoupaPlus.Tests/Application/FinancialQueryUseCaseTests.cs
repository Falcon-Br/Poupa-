using PoupaPlus.Application.Finance;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Tests.TestDoubles;

namespace PoupaPlus.Tests.Application;

public sealed class FinancialQueryUseCaseTests
{
    [Fact]
    public async Task GetNextMonthProjection_ScopesTransactionsToTheAuthenticatedUsersReferenceMonth()
    {
        var owner = Guid.NewGuid();
        var transactionRepository = new TransactionRepositoryStub(
        [
            NewTransaction(owner, 300m, new DateOnly(2026, 5, 10)),
            NewTransaction(owner, 450m, new DateOnly(2026, 6, 10))
        ]);
        var incomeRepository = new PredictableIncomeRepositoryStub(
        [
            new PredictableIncome(Guid.NewGuid(), owner, "Salário", 5_200m, "monthly")
        ]);
        var useCase = new GetNextMonthProjection(
            incomeRepository,
            transactionRepository,
            new CurrentUserStub(owner));

        var result = await useCase.ExecuteAsync(new GetNextMonthProjectionQuery(2026, 6));

        Assert.True(result.IsSuccess);
        Assert.Equal(new MonthlySummary(5_200m, 450m, 4_750m), result.Value);
        Assert.Equal(owner, transactionRepository.RequestedUserId);
        Assert.Equal(owner, incomeRepository.RequestedUserId);
        Assert.Equal(new DateOnly(2026, 6, 1), transactionRepository.Query!.From);
        Assert.Equal(new DateOnly(2026, 7, 1), transactionRepository.Query.To);
        Assert.Equal(0, transactionRepository.Query.Offset);
        Assert.Equal(int.MaxValue, transactionRepository.Query.Limit);
    }

    [Theory]
    [InlineData(2026, 13, "INVALID_MONTH")]
    [InlineData(0, 1, "INVALID_YEAR")]
    public async Task GetNextMonthProjection_RejectsInvalidCalendarInput(
        int year,
        int month,
        string expectedCode)
    {
        var transactionRepository = new TransactionRepositoryStub([]);
        var incomeRepository = new PredictableIncomeRepositoryStub([]);
        var useCase = new GetNextMonthProjection(
            incomeRepository,
            transactionRepository,
            new CurrentUserStub(Guid.NewGuid()));

        var result = await useCase.ExecuteAsync(new GetNextMonthProjectionQuery(year, month));

        Assert.True(result.IsFailure);
        Assert.Equal(expectedCode, result.Error.Code);
        Assert.Equal(0, transactionRepository.ListCalls);
        Assert.Equal(0, incomeRepository.ListCalls);
    }

    private static TransactionRecord NewTransaction(Guid userId, decimal amount, DateOnly occurredAt)
        => new(
            Guid.NewGuid(),
            userId,
            TransactionKind.FixedExpense,
            "Conta fixa",
            amount,
            null,
            occurredAt,
            DateTimeOffset.UtcNow);

    private sealed class TransactionRepositoryStub(IReadOnlyCollection<TransactionRecord> transactions)
        : ITransactionRepository
    {
        public Guid? RequestedUserId { get; private set; }
        public TransactionQuery? Query { get; private set; }
        public int ListCalls { get; private set; }

        public Task<TransactionRecord?> FindAsync(
            Guid userId,
            Guid transactionId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<TransactionRecord?>(null);

        public Task<IReadOnlyCollection<TransactionRecord>> ListAsync(
            Guid userId,
            TransactionQuery query,
            CancellationToken cancellationToken = default)
        {
            RequestedUserId = userId;
            Query = query;
            ListCalls++;
            return Task.FromResult(transactions);
        }

        public Task<int> CountAsync(
            Guid userId,
            DateOnly? from,
            DateOnly? to,
            CancellationToken cancellationToken = default)
            => Task.FromResult(0);

        public Task<TransactionRecord> UpsertAsync(
            Guid userId,
            TransactionRecord transaction,
            CancellationToken cancellationToken = default)
            => Task.FromResult(transaction);

        public Task<IReadOnlyCollection<TransactionRecord>> UpsertManyAsync(
            Guid userId,
            IReadOnlyCollection<TransactionRecord> records,
            CancellationToken cancellationToken = default)
            => Task.FromResult(records);

        public Task<int> DeleteAsync(
            Guid userId,
            IReadOnlyCollection<Guid> transactionIds,
            CancellationToken cancellationToken = default)
            => Task.FromResult(0);
    }

    private sealed class PredictableIncomeRepositoryStub(
        IReadOnlyCollection<PredictableIncome> predictableIncomes)
        : IPredictableIncomeRepository
    {
        public Guid? RequestedUserId { get; private set; }
        public int ListCalls { get; private set; }

        public Task<IReadOnlyCollection<PredictableIncome>> ListAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            RequestedUserId = userId;
            ListCalls++;
            return Task.FromResult(predictableIncomes);
        }

        public Task UpsertAsync(
            Guid userId,
            PredictableIncome income,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<bool> DeleteAsync(
            Guid userId,
            Guid incomeId,
            CancellationToken cancellationToken = default)
            => Task.FromResult(false);
    }
}