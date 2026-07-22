using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

public sealed record ApiError(string Code, string Message);
public sealed record RegisterAccountRequest(Guid? Id, string Name, string Email, string Password);
public sealed record LoginAccountRequest(string Email, string Password);
public sealed record PasswordResetRequest(string Email);
public sealed record PasswordResetConfirmRequest(string Email, string Token, string NewPassword);
public sealed record PasswordResetResponse(string Message);
public sealed record LocalUser(Guid Id, string Name, string Email, DateTimeOffset CreatedAt);
public sealed record SyncPushRequest(IReadOnlyCollection<SyncPushItemRequest> Items);
public sealed record SyncPushItemRequest(
    Guid QueueItemId,
    string Entity,
    Guid EntityId,
    string Operation,
    System.Text.Json.JsonElement Payload);
public sealed record SyncPushResponse(IReadOnlyCollection<SyncPushItemResult> Results);
public sealed record SyncPushItemResult(Guid QueueItemId, string Status, string? Message);
public sealed record HouseholdRecord(Guid Id, Guid OwnerUserId, string Name, DateTimeOffset CreatedAt);
public sealed record HouseholdMemberRecord(Guid Id, Guid HouseholdId, Guid? UserId, string Name, string Email, string Role, DateTimeOffset CreatedAt);
public sealed record CreateHouseholdRequest(Guid? Id, string Name);
public sealed record CreateHouseholdMemberRequest(Guid? Id, string? Name, string? Email, string Role);
public sealed record ChangeHouseholdMemberRoleRequest(string Role);
public sealed record CreateCategoryRequest(Guid? Id, string Name, string Color, Guid? HouseholdId);
public sealed record UpdateCategoryRequest(string Name, string Color);
public sealed record CreateBudgetRequest(Guid? Id, Guid CategoryId, string Name, string Color, string? BudgetKind, decimal? MonthlyAmount, decimal LimitAmount, string AllocationMode, decimal AllocationValue, string Preset, bool IsAutomatic);

public sealed record CreateTransactionRequest(
    Guid? Id,
    TransactionKind Kind,
    string Description,
    decimal Amount,
    Guid? CategoryId,
    DateOnly OccurredAt,
    string? Details = null);

public sealed record PagedTransactionsResponse(
    IReadOnlyCollection<TransactionRecord> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages);

public sealed record DeleteTransactionsRequest(IReadOnlyCollection<Guid> TransactionIds);
public sealed record DeleteTransactionsResponse(int DeletedCount);
public sealed record StatementImportRequest(IReadOnlyCollection<CreateTransactionRequest> Transactions);
public sealed record StatementImportResponse(int ImportedCount);

public sealed record CreateGoalRequest(
    Guid? Id,
    GoalKind Kind,
    string Name,
    decimal TargetAmount,
    decimal CurrentAmount,
    Guid? HouseholdId);

public sealed record CreatePredictableIncomeRequest(Guid? Id, string Description, decimal Amount);
public sealed record MonthlySummaryResponse(MonthlySummary Summary, IReadOnlyCollection<CategoryTotal> CategoryTotals);
