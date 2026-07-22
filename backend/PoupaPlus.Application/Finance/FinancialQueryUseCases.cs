using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Common;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Application.Finance;

public sealed record GetMonthlySummaryQuery(int Year, int Month);
public sealed record GetNextMonthProjectionQuery(int Year, int Month);
public sealed record MonthlyFinancialSummary(MonthlySummary Summary, IReadOnlyCollection<CategoryTotal> CategoryTotals);

public sealed class GetMonthlyFinancialSummary(
    IFinancialQueryService queryService,
    ICurrentUser currentUser)
{
    public async Task<Result<MonthlyFinancialSummary>> ExecuteAsync(
        GetMonthlySummaryQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.Month is < 1 or > 12)
        {
            return Invalid("INVALID_MONTH", "Mês deve estar entre 1 e 12.");
        }

        if (query.Year is < 1 or > 9999)
        {
            return Invalid("INVALID_YEAR", "Ano deve estar entre 1 e 9999.");
        }

        var userId = currentUser.UserId;
        var summary = await queryService.GetMonthlySummaryAsync(userId, query.Year, query.Month, cancellationToken);
        var totals = await queryService.GetExpenseTotalsAsync(userId, query.Year, query.Month, cancellationToken);
        return Result<MonthlyFinancialSummary>.Success(new MonthlyFinancialSummary(summary, totals));
    }

    private static Result<MonthlyFinancialSummary> Invalid(string code, string message)
        => Result<MonthlyFinancialSummary>.Failure(new ApplicationError(code, message, ApplicationErrorType.Validation));
}

public sealed class GetNextMonthProjection(
    IPredictableIncomeRepository predictableIncomeRepository,
    ITransactionRepository transactionRepository,
    ICurrentUser currentUser)
{
    public async Task<Result<MonthlySummary>> ExecuteAsync(
        GetNextMonthProjectionQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.Month is < 1 or > 12)
        {
            return Invalid("INVALID_MONTH", "MÃªs deve estar entre 1 e 12.");
        }

        if (query.Year is < 1 or > 9999)
        {
            return Invalid("INVALID_YEAR", "Ano deve estar entre 1 e 9999.");
        }

        var userId = currentUser.UserId;
        var from = new DateOnly(query.Year, query.Month, 1);
        DateOnly? to = query.Year == 9999 && query.Month == 12
            ? null
            : from.AddMonths(1);
        var incomes = await predictableIncomeRepository.ListAsync(userId, cancellationToken);
        var transactions = await transactionRepository.ListAsync(
            userId,
            new TransactionQuery(from, to, 0, int.MaxValue),
            cancellationToken);
        var projection = FinanceCalculator.ProjectNextMonth(
            incomes,
            transactions,
            query.Year,
            query.Month);
        return Result<MonthlySummary>.Success(projection);
    }

    private static Result<MonthlySummary> Invalid(string code, string message)
        => Result<MonthlySummary>.Failure(new ApplicationError(code, message, ApplicationErrorType.Validation));
}
