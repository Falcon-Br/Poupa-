using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Common;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Application.Transactions;

public sealed record ListTransactionsQuery(
    int? Page,
    int? PageSize,
    int? Year,
    int? Month);

public sealed record TransactionPage(
    IReadOnlyCollection<TransactionRecord> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages);

public sealed record CreateTransactionCommand(
    Guid? Id,
    TransactionKind Kind,
    string Description,
    decimal Amount,
    Guid? CategoryId,
    DateOnly OccurredAt,
    string? Details = null);

public sealed record DeleteTransactionsCommand(IReadOnlyCollection<Guid> TransactionIds);
public sealed record ImportStatementCommand(IReadOnlyCollection<CreateTransactionCommand> Transactions);
public sealed record DeleteTransactionsResult(int DeletedCount);
public sealed record ImportStatementResult(int ImportedCount);

public sealed class ListTransactions(
    ITransactionRepository transactionRepository,
    ICurrentUser currentUser)
{
    public async Task<Result<TransactionPage>> ExecuteAsync(
        ListTransactionsQuery query,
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

        DateOnly? from = null;
        DateOnly? to = null;
        if (query.Year.HasValue && query.Month.HasValue)
        {
            from = new DateOnly(query.Year.Value, query.Month.Value, 1);
            to = from.Value.AddMonths(1);
        }

        var userId = currentUser.UserId;
        var page = Math.Max(1, query.Page ?? 1);
        var pageSize = Math.Clamp(query.PageSize ?? 10, 1, 100);
        var totalItems = await transactionRepository.CountAsync(userId, from, to, cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        var currentPage = Math.Min(page, totalPages);
        var items = await transactionRepository.ListAsync(
            userId,
            new TransactionQuery(from, to, (currentPage - 1) * pageSize, pageSize),
            cancellationToken);

        return Result<TransactionPage>.Success(new TransactionPage(
            items,
            currentPage,
            pageSize,
            totalItems,
            totalPages));
    }

    private static Result<TransactionPage> Invalid(string code, string message)
        => Result<TransactionPage>.Failure(new ApplicationError(code, message, ApplicationErrorType.Validation));
}

public sealed class CreateTransaction(
    ITransactionRepository transactionRepository,
    IClock clock,
    ICurrentUser currentUser)
{
    public async Task<Result<TransactionRecord>> ExecuteAsync(
        CreateTransactionCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = Validate(command);
        if (validation is not null)
        {
            return Result<TransactionRecord>.Failure(validation);
        }

        var userId = currentUser.UserId;
        var transaction = ToRecord(command, userId, clock.UtcNow);
        var persisted = await transactionRepository.UpsertAsync(userId, transaction, cancellationToken);
        return Result<TransactionRecord>.Success(persisted);
    }

    internal static ApplicationError? Validate(CreateTransactionCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.Description))
        {
            return Invalid("INVALID_DESCRIPTION", "Informe uma descrição.");
        }

        return command.Amount <= 0
            ? Invalid("INVALID_AMOUNT", "Informe um valor maior que zero.")
            : null;
    }

    internal static TransactionRecord ToRecord(
        CreateTransactionCommand command,
        Guid ownerUserId,
        DateTimeOffset createdAt)
        => new(
            command.Id ?? Guid.NewGuid(),
            ownerUserId,
            command.Kind,
            command.Description.Trim(),
            command.Amount,
            command.CategoryId,
            command.OccurredAt,
            createdAt,
            NormalizeDetails(command.Details));

    private static string? NormalizeDetails(string? details)
    {
        var normalized = details?.Trim();
        return string.IsNullOrEmpty(normalized) ? null : normalized;
    }

    private static ApplicationError Invalid(string code, string message)
        => new(code, message, ApplicationErrorType.Validation);
}

public sealed class DeleteTransactions(
    ITransactionRepository transactionRepository,
    ICurrentUser currentUser)
{
    public async Task<Result<DeleteTransactionsResult>> ExecuteAsync(
        DeleteTransactionsCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.TransactionIds.Count == 0)
        {
            return Invalid("EMPTY_TRANSACTION_SELECTION", "Informe ao menos uma transação.");
        }

        var deleted = await transactionRepository.DeleteAsync(
            currentUser.UserId,
            command.TransactionIds,
            cancellationToken);
        return Result<DeleteTransactionsResult>.Success(new DeleteTransactionsResult(deleted));
    }

    private static Result<DeleteTransactionsResult> Invalid(string code, string message)
        => Result<DeleteTransactionsResult>.Failure(new ApplicationError(code, message, ApplicationErrorType.Validation));
}

public sealed class ImportStatement(
    ITransactionRepository transactionRepository,
    IClock clock,
    ICurrentUser currentUser)
{
    public async Task<Result<ImportStatementResult>> ExecuteAsync(
        ImportStatementCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.Transactions.Count > 200)
        {
            return Invalid("IMPORT_TOO_LARGE", "Importe no máximo 200 linhas por vez.");
        }

        var userId = currentUser.UserId;
        var validTransactions = command.Transactions
            .Where(item => !string.IsNullOrWhiteSpace(item.Description) && item.Amount > 0)
            .Select(item => CreateTransaction.ToRecord(item, userId, clock.UtcNow))
            .ToArray();
        var persisted = await transactionRepository.UpsertManyAsync(userId, validTransactions, cancellationToken);
        return Result<ImportStatementResult>.Success(new ImportStatementResult(persisted.Count));
    }

    private static Result<ImportStatementResult> Invalid(string code, string message)
        => Result<ImportStatementResult>.Failure(new ApplicationError(code, message, ApplicationErrorType.Validation));
}
