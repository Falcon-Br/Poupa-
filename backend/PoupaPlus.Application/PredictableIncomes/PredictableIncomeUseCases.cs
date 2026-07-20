using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Common;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Application.PredictableIncomes;

public sealed record CreatePredictableIncomeCommand(
    Guid? Id,
    string Description,
    decimal Amount);

public sealed class ListPredictableIncomes(
    IPredictableIncomeRepository incomeRepository,
    ICurrentUser currentUser)
{
    public Task<IReadOnlyCollection<PredictableIncome>> ExecuteAsync(
        CancellationToken cancellationToken = default)
        => incomeRepository.ListAsync(currentUser.UserId, cancellationToken);
}

public sealed class CreatePredictableIncome(
    IPredictableIncomeRepository incomeRepository,
    ICurrentUser currentUser)
{
    public async Task<Result<PredictableIncome>> ExecuteAsync(
        CreatePredictableIncomeCommand command,
        CancellationToken cancellationToken = default)
    {
        var description = command.Description?.Trim();
        if (string.IsNullOrWhiteSpace(description))
        {
            return Invalid("INVALID_INCOME", "Informe a descrição da renda.");
        }

        if (command.Amount <= 0)
        {
            return Invalid("INVALID_INCOME_AMOUNT", "Informe uma renda maior que zero.");
        }

        var userId = currentUser.UserId;
        var income = new PredictableIncome(
            command.Id ?? Guid.NewGuid(),
            userId,
            description,
            command.Amount,
            "monthly");
        await incomeRepository.UpsertAsync(userId, income, cancellationToken);
        return Result<PredictableIncome>.Success(income);
    }

    private static Result<PredictableIncome> Invalid(string code, string message)
        => Result<PredictableIncome>.Failure(new ApplicationError(code, message, ApplicationErrorType.Validation));
}
