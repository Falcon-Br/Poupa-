using PoupaPlus.Application.Goals;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Application.PredictableIncomes;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Tests.TestDoubles;

namespace PoupaPlus.Tests.Application;

public sealed class PlanningUseCaseTests
{
    [Fact]
    public async Task CreateGoal_ValidatesAndPersistsTheNormalizedGoal()
    {
        var repository = new GoalRepositoryStub();
        var userId = Guid.NewGuid();
        var useCase = new CreateGoal(repository, new CurrentUserStub(userId));

        var result = await useCase.ExecuteAsync(new CreateGoalCommand(
            null,
            GoalKind.Saving,
            "  Reserva  ",
            10_000m,
            500m,
            null));

        Assert.True(result.IsSuccess);
        Assert.Equal("Reserva", result.Value.Name);
        Assert.Equal(userId, result.Value.UserId);
        Assert.Equal(result.Value, repository.SavedGoal);
    }

    [Theory]
    [InlineData(0, 0, "INVALID_GOAL_AMOUNT")]
    [InlineData(-1, 0, "INVALID_GOAL_AMOUNT")]
    [InlineData(100, -1, "INVALID_GOAL_AMOUNT")]
    public async Task CreateGoal_RejectsInvalidAmounts(
        decimal target,
        decimal current,
        string expectedCode)
    {
        var useCase = new CreateGoal(new GoalRepositoryStub(), new CurrentUserStub(Guid.NewGuid()));

        var result = await useCase.ExecuteAsync(new CreateGoalCommand(
            null,
            GoalKind.Saving,
            "Reserva",
            target,
            current,
            null));

        Assert.True(result.IsFailure);
        Assert.Equal(expectedCode, result.Error.Code);
    }

    [Fact]
    public async Task CreatePredictableIncome_ValidatesAndPersistsMonthlyIncome()
    {
        var repository = new IncomeRepositoryStub();
        var userId = Guid.NewGuid();
        var useCase = new CreatePredictableIncome(repository, new CurrentUserStub(userId));

        var result = await useCase.ExecuteAsync(new CreatePredictableIncomeCommand(
            null,
            "  Salário  ",
            5_000m));

        Assert.True(result.IsSuccess);
        Assert.Equal("Salário", result.Value.Description);
        Assert.Equal("monthly", result.Value.Frequency);
        Assert.Equal(userId, result.Value.UserId);
        Assert.Equal(result.Value, repository.SavedIncome);
    }

    [Theory]
    [InlineData("", 100, "INVALID_INCOME")]
    [InlineData("Salário", 0, "INVALID_INCOME_AMOUNT")]
    public async Task CreatePredictableIncome_RejectsInvalidInput(
        string description,
        decimal amount,
        string expectedCode)
    {
        var useCase = new CreatePredictableIncome(
            new IncomeRepositoryStub(),
            new CurrentUserStub(Guid.NewGuid()));

        var result = await useCase.ExecuteAsync(new CreatePredictableIncomeCommand(
            null,
            description,
            amount));

        Assert.True(result.IsFailure);
        Assert.Equal(expectedCode, result.Error.Code);
    }

    private sealed class GoalRepositoryStub : IGoalRepository
    {
        public Goal? SavedGoal { get; private set; }
        public Task<IReadOnlyCollection<Goal>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<Goal>>([]);
        public Task UpsertAsync(Guid userId, Goal goal, CancellationToken cancellationToken = default)
        {
            SavedGoal = goal;
            return Task.CompletedTask;
        }
        public Task<bool> DeleteAsync(Guid userId, Guid goalId, CancellationToken cancellationToken = default)
            => Task.FromResult(false);
    }

    private sealed class IncomeRepositoryStub : IPredictableIncomeRepository
    {
        public PredictableIncome? SavedIncome { get; private set; }
        public Task<IReadOnlyCollection<PredictableIncome>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<PredictableIncome>>([]);
        public Task UpsertAsync(Guid userId, PredictableIncome income, CancellationToken cancellationToken = default)
        {
            SavedIncome = income;
            return Task.CompletedTask;
        }
        public Task<bool> DeleteAsync(Guid userId, Guid incomeId, CancellationToken cancellationToken = default)
            => Task.FromResult(false);
    }
}
