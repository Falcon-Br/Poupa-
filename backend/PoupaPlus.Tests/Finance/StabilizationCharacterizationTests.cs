using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Tests.Finance;

public sealed class StabilizationCharacterizationTests
{
    private static readonly Guid UserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public void TransactionKinds_KeepAllSupportedFinancialClassificationsDistinct()
    {
        TransactionKind[] kinds =
        [
            TransactionKind.FixedIncome,
            TransactionKind.VariableIncome,
            TransactionKind.FixedExpense,
            TransactionKind.VariableExpense
        ];

        Assert.Equal(4, kinds.Distinct().Count());
    }

    [Fact]
    public void TransactionRecord_CurrentBackendContractDoesNotContainDetails()
    {
        var propertyNames = typeof(TransactionRecord).GetProperties().Select(property => property.Name);

        Assert.DoesNotContain("Details", propertyNames);
    }

    [Fact]
    public void SummarizeMonth_CanComparePeriodsWhenTheCompleteDatasetIsProvided()
    {
        TransactionRecord[] transactions =
        [
            NewTransaction(TransactionKind.FixedExpense, 300m, new DateOnly(2026, 5, 10)),
            NewTransaction(TransactionKind.FixedExpense, 450m, new DateOnly(2026, 6, 10))
        ];

        Assert.Equal(300m, FinanceCalculator.SummarizeMonth(transactions, 2026, 5).Expenses);
        Assert.Equal(450m, FinanceCalculator.SummarizeMonth(transactions, 2026, 6).Expenses);
    }

    [Fact]
    public void ProjectNextMonth_CurrentlyAccumulatesFixedExpensesAcrossHistoricalPeriods()
    {
        TransactionRecord[] transactions =
        [
            NewTransaction(TransactionKind.FixedExpense, 300m, new DateOnly(2026, 5, 10)),
            NewTransaction(TransactionKind.FixedExpense, 450m, new DateOnly(2026, 6, 10))
        ];

        var result = FinanceCalculator.ProjectNextMonth([], transactions);

        Assert.Equal(750m, result.Expenses);
    }

    [Fact]
    public void Category_CurrentContractCarriesOwnerNameAndColor()
    {
        var category = new Category(Guid.NewGuid(), UserId, "Moradia", "#176b5b");

        Assert.Equal(UserId, category.UserId);
        Assert.Equal("Moradia", category.Name);
        Assert.Equal("#176b5b", category.Color);
    }

    private static TransactionRecord NewTransaction(TransactionKind kind, decimal amount, DateOnly occurredAt)
    {
        return new TransactionRecord(
            Guid.NewGuid(),
            UserId,
            kind,
            "Caracterização",
            amount,
            null,
            occurredAt,
            DateTimeOffset.UtcNow);
    }
}
