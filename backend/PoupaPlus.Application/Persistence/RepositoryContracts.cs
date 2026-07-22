using PoupaPlus.Domain.Accounts;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Domain.Households;
using PoupaPlus.Domain.Sync;

namespace PoupaPlus.Application.Persistence;

public interface IAccountRepository
{
    Task<Account?> FindByIdAsync(Guid accountId, CancellationToken cancellationToken = default);
    Task<Account?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task AddAsync(Account account, CancellationToken cancellationToken = default);
    Task UpdatePasswordHashAsync(Guid accountId, string passwordHash, CancellationToken cancellationToken = default);
}

public interface IHouseholdRepository
{
    Task<Household?> FindOwnedAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Household?> FindForMemberAsync(Guid userId, Guid householdId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<HouseholdMember>> ListMembersAsync(Guid userId, Guid householdId, CancellationToken cancellationToken = default);
    Task<bool> CanManageMembersAsync(Guid userId, Guid householdId, CancellationToken cancellationToken = default);
    Task<HouseholdMember?> FindMemberForManagementAsync(Guid userId, Guid householdId, Guid memberId, CancellationToken cancellationToken = default);
    Task<Household> UpsertAsync(Guid userId, Household household, CancellationToken cancellationToken = default);
    Task<HouseholdMember> UpsertMemberAsync(Guid userId, HouseholdMember member, CancellationToken cancellationToken = default);
    Task<bool> RemoveMemberAsync(Guid userId, Guid householdId, Guid memberId, CancellationToken cancellationToken = default);
}

public interface ITransactionRepository
{
    Task<TransactionRecord?> FindAsync(Guid userId, Guid transactionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<TransactionRecord>> ListAsync(Guid userId, TransactionQuery query, CancellationToken cancellationToken = default);
    Task<int> CountAsync(Guid userId, DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default);
    Task<TransactionRecord> UpsertAsync(Guid userId, TransactionRecord transaction, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<TransactionRecord>> UpsertManyAsync(Guid userId, IReadOnlyCollection<TransactionRecord> transactions, CancellationToken cancellationToken = default);
    Task<int> DeleteAsync(Guid userId, IReadOnlyCollection<Guid> transactionIds, CancellationToken cancellationToken = default);
}

public sealed record TransactionQuery(DateOnly? From, DateOnly? To, int Offset, int Limit);

public interface IFinancialQueryService
{
    Task<MonthlySummary> GetMonthlySummaryAsync(Guid userId, int year, int month, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<CategoryTotal>> GetExpenseTotalsAsync(Guid userId, int year, int month, CancellationToken cancellationToken = default);
}

public interface ICategoryRepository
{
    Task<IReadOnlyCollection<Category>> ListAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Category?> FindAsync(Guid userId, Guid categoryId, CancellationToken cancellationToken = default);
    Task UpsertAsync(Guid userId, Category category, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(Guid userId, Category category, CancellationToken cancellationToken = default);
    Task<CategoryDeleteResult> DeleteAsync(Guid userId, Guid categoryId, CancellationToken cancellationToken = default);
}

public enum CategoryDeleteResult
{
    Deleted,
    NotFound,
    InUse
}

public interface IGoalRepository
{
    Task<IReadOnlyCollection<Goal>> ListAsync(Guid userId, CancellationToken cancellationToken = default);
    Task UpsertAsync(Guid userId, Goal goal, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid userId, Guid goalId, CancellationToken cancellationToken = default);
}

public interface IBudgetRepository
{
    Task<IReadOnlyCollection<Budget>> ListAsync(Guid userId, CancellationToken cancellationToken = default);
    Task UpsertAsync(Guid userId, Budget budget, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid userId, Guid budgetId, CancellationToken cancellationToken = default);
}

public interface IPredictableIncomeRepository
{
    Task<IReadOnlyCollection<PredictableIncome>> ListAsync(Guid userId, CancellationToken cancellationToken = default);
    Task UpsertAsync(Guid userId, PredictableIncome income, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid userId, Guid incomeId, CancellationToken cancellationToken = default);
}

public interface ISyncRepository
{
    Task<SyncReceipt?> FindReceiptAsync(Guid userId, Guid queueItemId, CancellationToken cancellationToken = default);
    Task SaveReceiptAsync(
        SyncReceipt receipt,
        string entity,
        Guid entityId,
        string operation,
        CancellationToken cancellationToken = default);
}
