using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Common;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Application.Goals;

public sealed record CreateGoalCommand(
    Guid? Id,
    GoalKind Kind,
    string Name,
    decimal TargetAmount,
    decimal CurrentAmount,
    Guid? HouseholdId);

public sealed class ListGoals(IGoalRepository goalRepository, ICurrentUser currentUser)
{
    public Task<IReadOnlyCollection<Goal>> ExecuteAsync(CancellationToken cancellationToken = default)
        => goalRepository.ListAsync(currentUser.UserId, cancellationToken);
}

public sealed class CreateGoal(IGoalRepository goalRepository, ICurrentUser currentUser)
{
    public async Task<Result<Goal>> ExecuteAsync(
        CreateGoalCommand command,
        CancellationToken cancellationToken = default)
    {
        var name = command.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return Invalid("INVALID_GOAL", "Informe o nome da meta.");
        }

        if (command.TargetAmount <= 0 || command.CurrentAmount < 0)
        {
            return Invalid("INVALID_GOAL_AMOUNT", "Valores da meta inválidos.");
        }

        var userId = currentUser.UserId;
        var goal = new Goal(
            command.Id ?? Guid.NewGuid(),
            userId,
            command.Kind,
            name,
            command.TargetAmount,
            command.CurrentAmount,
            command.HouseholdId);
        await goalRepository.UpsertAsync(userId, goal, cancellationToken);
        return Result<Goal>.Success(goal);
    }

    private static Result<Goal> Invalid(string code, string message)
        => Result<Goal>.Failure(new ApplicationError(code, message, ApplicationErrorType.Validation));
}
