using System.Text.Json;
using System.Text.Json.Serialization;
using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Budgets;
using PoupaPlus.Application.Categories;
using PoupaPlus.Application.Goals;
using PoupaPlus.Application.Households;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Application.PredictableIncomes;
using PoupaPlus.Application.Transactions;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Domain.Sync;

namespace PoupaPlus.Application.Sync;

public sealed record SyncMutationCommand(
    Guid QueueItemId,
    string Entity,
    Guid EntityId,
    string Operation,
    JsonElement Payload);

public sealed record PushSyncBatchCommand(IReadOnlyCollection<SyncMutationCommand> Items);
public sealed record SyncMutationResult(Guid QueueItemId, string Status, string? Message);
public sealed record PushSyncBatchResult(IReadOnlyCollection<SyncMutationResult> Results);

public sealed class PushSyncBatch(
    ISyncRepository syncRepository,
    ITransactionRepository transactionRepository,
    IGoalRepository goalRepository,
    IBudgetRepository budgetRepository,
    CreateHousehold createHousehold,
    CreateHouseholdMember createHouseholdMember,
    CreateCategory createCategory,
    UpdateCategory updateCategory,
    DeleteCategory deleteCategory,
    CreateTransaction createTransaction,
    CreateGoal createGoal,
    UpsertBudget upsertBudget,
    CreatePredictableIncome createPredictableIncome,
    IClock clock,
    ICurrentUser currentUser)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<PushSyncBatchResult> ExecuteAsync(
        PushSyncBatchCommand command,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId;
        var results = new List<SyncMutationResult>(command.Items.Count);
        foreach (var item in command.Items)
        {
            results.Add(await ProcessAsync(item, userId, cancellationToken));
        }

        return new PushSyncBatchResult(results);
    }

    private async Task<SyncMutationResult> ProcessAsync(
        SyncMutationCommand item,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var priorReceipt = await syncRepository.FindReceiptAsync(userId, item.QueueItemId, cancellationToken);
        if (priorReceipt is not null)
        {
            return new SyncMutationResult(item.QueueItemId, ToStatus(priorReceipt.Status), priorReceipt.Message);
        }

        try
        {
            var error = await ApplyAsync(item, userId, cancellationToken);
            return error is null
                ? await CompleteAsync(item, userId, SyncReceiptStatus.Synced, null, cancellationToken)
                : await CompleteAsync(item, userId, SyncReceiptStatus.Failed, error, cancellationToken);
        }
        catch (JsonException)
        {
            return await CompleteAsync(
                item,
                userId,
                SyncReceiptStatus.Failed,
                "Payload de sincronização inválido.",
                cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return await CompleteAsync(
                item,
                userId,
                SyncReceiptStatus.Failed,
                "Não foi possível processar o item de sincronização.",
                cancellationToken);
        }
    }

    private async Task<string?> ApplyAsync(
        SyncMutationCommand item,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var operation = item.Operation.ToLowerInvariant();
        switch (item.Entity)
        {
            case "household":
                if (operation != "create") return Unsupported(item);
                var household = Deserialize<CreateHouseholdPayload>(item.Payload);
                var householdResult = await createHousehold.ExecuteAsync(
                    new CreateHouseholdCommand(household.Id, household.Name),
                    cancellationToken);
                return householdResult.IsFailure ? householdResult.Error.Message : null;

            case "household_member":
                if (operation != "create") return Unsupported(item);
                var member = Deserialize<CreateHouseholdMemberPayload>(item.Payload);
                var memberResult = await createHouseholdMember.ExecuteAsync(
                    new CreateHouseholdMemberCommand(
                        member.HouseholdId,
                        member.Id,
                        member.Name,
                        member.Email,
                        member.Role),
                    cancellationToken);
                return memberResult.IsFailure ? memberResult.Error.Message : null;

            case "category":
                if (operation == "delete")
                {
                    var deleteCategoryResult = await deleteCategory.ExecuteAsync(item.EntityId, cancellationToken);
                    return deleteCategoryResult.IsFailure && deleteCategoryResult.Error.Code != "CATEGORY_NOT_FOUND"
                        ? deleteCategoryResult.Error.Message
                        : null;
                }

                if (operation is not ("create" or "update")) return Unsupported(item);
                var category = Deserialize<CreateCategoryPayload>(item.Payload);
                if (operation == "update")
                {
                    var updateCategoryResult = await updateCategory.ExecuteAsync(
                        new UpdateCategoryCommand(item.EntityId, category.Name, category.Color),
                        cancellationToken);
                    return updateCategoryResult.IsFailure ? updateCategoryResult.Error.Message : null;
                }

                var categoryResult = await createCategory.ExecuteAsync(
                    new CreateCategoryCommand(category.Id, category.Name, category.Color, category.HouseholdId),
                    cancellationToken);
                return categoryResult.IsFailure ? categoryResult.Error.Message : null;

            case "transaction":
                if (operation == "delete")
                {
                    await transactionRepository.DeleteAsync(userId, [item.EntityId], cancellationToken);
                    return null;
                }

                if (operation is not ("create" or "update")) return Unsupported(item);
                var transaction = Deserialize<CreateTransactionPayload>(item.Payload);
                var transactionResult = await createTransaction.ExecuteAsync(
                    new CreateTransactionCommand(
                        transaction.Id,
                        transaction.Kind,
                        transaction.Description,
                        transaction.Amount,
                        transaction.CategoryId,
                        transaction.OccurredAt,
                        transaction.Details),
                    cancellationToken);
                return transactionResult.IsFailure ? transactionResult.Error.Message : null;

            case "goal":
                if (operation == "delete")
                {
                    await goalRepository.DeleteAsync(userId, item.EntityId, cancellationToken);
                    return null;
                }

                if (operation is not ("create" or "update")) return Unsupported(item);
                var goal = Deserialize<CreateGoalPayload>(item.Payload);
                var goalResult = await createGoal.ExecuteAsync(
                    new CreateGoalCommand(
                        goal.Id,
                        goal.Kind,
                        goal.Name,
                        goal.TargetAmount,
                        goal.CurrentAmount,
                        goal.HouseholdId),
                    cancellationToken);
                return goalResult.IsFailure ? goalResult.Error.Message : null;

            case "budget":
                if (operation == "delete")
                {
                    await budgetRepository.DeleteAsync(userId, item.EntityId, cancellationToken);
                    return null;
                }

                if (operation is not ("create" or "update")) return Unsupported(item);
                await upsertBudget.ExecuteAsync(Deserialize<UpsertBudgetCommand>(item.Payload), cancellationToken);
                return null;

            case "predictable_income":
                if (operation != "create") return Unsupported(item);
                var income = Deserialize<CreatePredictableIncomePayload>(item.Payload);
                var incomeResult = await createPredictableIncome.ExecuteAsync(
                    new CreatePredictableIncomeCommand(income.Id, income.Description, income.Amount),
                    cancellationToken);
                return incomeResult.IsFailure ? incomeResult.Error.Message : null;

            default:
                return $"Entidade '{item.Entity}' não suportada pelo serviço de sincronização.";
        }
    }

    private async Task<SyncMutationResult> CompleteAsync(
        SyncMutationCommand item,
        Guid userId,
        SyncReceiptStatus status,
        string? message,
        CancellationToken cancellationToken)
    {
        var receipt = new SyncReceipt(userId, item.QueueItemId, status, message, clock.UtcNow);
        await syncRepository.SaveReceiptAsync(
            receipt,
            item.Entity,
            item.EntityId,
            item.Operation,
            cancellationToken);
        return new SyncMutationResult(item.QueueItemId, ToStatus(status), message);
    }

    private static string Unsupported(SyncMutationCommand item)
        => $"Operação '{item.Operation}' ainda não suportada para {item.Entity}.";

    private static string ToStatus(SyncReceiptStatus status) => status switch
    {
        SyncReceiptStatus.Synced => "synced",
        SyncReceiptStatus.Conflict => "conflict",
        _ => "failed"
    };

    private static T Deserialize<T>(JsonElement payload)
        => payload.Deserialize<T>(JsonOptions)
            ?? throw new JsonException("Empty synchronization payload.");

    private sealed record CreateHouseholdPayload(Guid? Id, string Name);
    private sealed record CreateHouseholdMemberPayload(
        Guid? Id,
        Guid HouseholdId,
        string? Name,
        string? Email,
        string Role);
    private sealed record CreateCategoryPayload(Guid? Id, string Name, string Color, Guid? HouseholdId);
    private sealed record CreateTransactionPayload(
        Guid? Id,
        TransactionKind Kind,
        string Description,
        decimal Amount,
        Guid? CategoryId,
        DateOnly OccurredAt,
        string? Details = null);
    private sealed record CreateGoalPayload(
        Guid? Id,
        GoalKind Kind,
        string Name,
        decimal TargetAmount,
        decimal CurrentAmount,
        Guid? HouseholdId);
    private sealed record CreatePredictableIncomePayload(Guid? Id, string Description, decimal Amount);
}
