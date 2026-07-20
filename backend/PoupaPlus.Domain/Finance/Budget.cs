namespace PoupaPlus.Domain.Finance;

public sealed record Budget(
    Guid Id,
    Guid UserId,
    Guid CategoryId,
    string Name,
    string Color,
    BudgetKind Kind,
    decimal MonthlyAmount,
    decimal LimitAmount,
    string AllocationMode,
    decimal AllocationValue,
    string Preset,
    bool IsAutomatic,
    DateTimeOffset CreatedAt);

public enum BudgetKind
{
    Income,
    Expense
}
