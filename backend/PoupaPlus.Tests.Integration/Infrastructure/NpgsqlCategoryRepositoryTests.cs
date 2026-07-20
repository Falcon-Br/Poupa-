using Npgsql;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Infrastructure.Persistence;
using PoupaPlus.Infrastructure.Persistence.Repositories;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class NpgsqlCategoryRepositoryTests(PostgresFixture database) : IAsyncLifetime
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _otherUserId = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await database.ResetAsync();
        await database.ExecuteAsync(
            "INSERT INTO users (id, name, email) VALUES (@id, 'Category Owner', @email), (@otherId, 'Other Owner', @otherEmail)",
            new NpgsqlParameter("id", _userId),
            new NpgsqlParameter("email", $"{_userId:N}@example.test"),
            new NpgsqlParameter("otherId", _otherUserId),
            new NpgsqlParameter("otherEmail", $"{_otherUserId:N}@example.test"));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ListAsync_SeedsAndReturnsTheAuthoritativeDefaults()
    {
        var repository = CreateRepository();

        var categories = await repository.ListAsync(_userId);

        Assert.Equal(20, categories.Count);
        Assert.Contains(categories, category => category.Name == "Moradia");
        Assert.Contains(categories, category => category.Name == "Alimentação");
        Assert.Contains(categories, category => category.Name == "Saúde");
        Assert.Contains(categories, category => category.Name == "Revisar depois");
        Assert.All(categories, category => Assert.Equal(_userId, category.UserId));
    }

    [Fact]
    public async Task UpsertAndFind_AreConstrainedByOwner()
    {
        var repository = CreateRepository();
        var category = new Category(Guid.NewGuid(), _userId, "Viagem", "#123456");

        await repository.UpsertAsync(_userId, category);

        Assert.Equal(category, await repository.FindAsync(_userId, category.Id));
        Assert.Null(await repository.FindAsync(_otherUserId, category.Id));
    }

    [Fact]
    public async Task Upsert_RejectsAMismatchedOwnerBeforeOpeningSqlScope()
    {
        var repository = CreateRepository();
        var category = new Category(Guid.NewGuid(), _otherUserId, "Viagem", "#123456");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.UpsertAsync(_userId, category));
    }

    private NpgsqlCategoryRepository CreateRepository()
    {
        return new NpgsqlCategoryRepository(new NpgsqlConnectionFactory(new DatabaseOptions
        {
            ConnectionString = database.ConnectionString,
            CommandTimeoutSeconds = 10
        }));
    }
}
