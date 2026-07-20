using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Application.Budgets;

public sealed record UpsertBudgetCommand(
    Guid? Id,
    Guid CategoryId,
    string Name,
    string Color,
    string? BudgetKind,
    decimal? MonthlyAmount,
    decimal LimitAmount,
    string AllocationMode,
    decimal AllocationValue,
    string Preset,
    bool IsAutomatic);

public sealed class UpsertBudget(
    IBudgetRepository budgetRepository,
    IClock clock,
    ICurrentUser currentUser)
{
    public async Task<Budget> ExecuteAsync(
        UpsertBudgetCommand command,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId;
        var budget = new Budget(
            command.Id ?? Guid.NewGuid(),
            userId,
            command.CategoryId,
            command.Name.Trim(),
            command.Color,
            string.Equals(command.BudgetKind, "income", StringComparison.OrdinalIgnoreCase)
                ? BudgetKind.Income
                : BudgetKind.Expense,
            command.MonthlyAmount ?? command.LimitAmount,
            command.LimitAmount,
            command.AllocationMode.Trim(),
            command.AllocationValue,
            command.Preset.Trim(),
            command.IsAutomatic,
            clock.UtcNow);
        await budgetRepository.UpsertAsync(userId, budget, cancellationToken);
        return budget;
    }
}
