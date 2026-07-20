using Npgsql;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Infrastructure.Persistence;
using PoupaPlus.Infrastructure.Persistence.Repositories;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class NpgsqlPlanningRepositoryTests(PostgresFixture database) : IAsyncLifetime
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _otherUserId = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await database.ResetAsync();
        await database.ExecuteAsync(
            "INSERT INTO users (id, name, email) VALUES (@id, 'Planning Owner', @email), (@otherId, 'Other Owner', @otherEmail)",
            new NpgsqlParameter("id", _userId),
            new NpgsqlParameter("email", $"{_userId:N}@example.test"),
            new NpgsqlParameter("otherId", _otherUserId),
            new NpgsqlParameter("otherEmail", $"{_otherUserId:N}@example.test"));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GoalRepository_RoundTripsAndScopesByUser()
    {
        var repository = new NpgsqlGoalRepository(CreateFactory());
        var goal = new Goal(Guid.NewGuid(), _userId, GoalKind.Debt, "Cartão", 2_000m, 250m);

        await repository.UpsertAsync(_userId, goal);

        Assert.Equal([goal], await repository.ListAsync(_userId));
        Assert.Empty(await repository.ListAsync(_otherUserId));
        Assert.True(await repository.DeleteAsync(_userId, goal.Id));
    }

    [Fact]
    public async Task PredictableIncomeRepository_RoundTripsAndScopesByUser()
    {
        var repository = new NpgsqlPredictableIncomeRepository(CreateFactory());
        var income = new PredictableIncome(Guid.NewGuid(), _userId, "Salário", 5_000m, "monthly");

        await repository.UpsertAsync(_userId, income);

        Assert.Equal([income], await repository.ListAsync(_userId));
        Assert.Empty(await repository.ListAsync(_otherUserId));
        Assert.True(await repository.DeleteAsync(_userId, income.Id));
    }

    private NpgsqlConnectionFactory CreateFactory() => new(new DatabaseOptions
    {
        ConnectionString = database.ConnectionString,
        CommandTimeoutSeconds = 10
    });
}
