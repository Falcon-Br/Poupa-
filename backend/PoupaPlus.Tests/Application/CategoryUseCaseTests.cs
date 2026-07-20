using PoupaPlus.Application.Categories;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Tests.TestDoubles;

namespace PoupaPlus.Tests.Application;

public sealed class CategoryUseCaseTests
{
    [Fact]
    public async Task CreateCategory_NormalizesAndPersistsAValidCategory()
    {
        var repository = new CategoryRepositoryStub();
        var userId = Guid.NewGuid();
        var useCase = new CreateCategory(repository, new CurrentUserStub(userId));

        var result = await useCase.ExecuteAsync(new CreateCategoryCommand(
            null,
            "  Alimentação  ",
            "#f97316",
            null));

        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
        Assert.Equal("Alimentação", result.Value.Name);
        Assert.Equal(userId, repository.SavedUserId);
        Assert.Equal(result.Value, repository.SavedCategory);
    }

    [Fact]
    public async Task CreateCategory_RejectsInvalidNameWithoutPersistence()
    {
        var repository = new CategoryRepositoryStub();
        var useCase = new CreateCategory(repository, new CurrentUserStub(Guid.NewGuid()));

        var result = await useCase.ExecuteAsync(new CreateCategoryCommand(
            null,
            "   ",
            "#000000",
            null));

        Assert.True(result.IsFailure);
        Assert.Equal("INVALID_CATEGORY", result.Error.Code);
        Assert.Null(repository.SavedCategory);
    }

    [Fact]
    public async Task ListCategories_DelegatesTheAuthenticatedUserScopeAndCancellation()
    {
        var category = new Category(Guid.NewGuid(), Guid.NewGuid(), "Casa", "#176b5b");
        var repository = new CategoryRepositoryStub { Categories = [category] };
        var useCase = new ListCategories(repository, new CurrentUserStub(category.UserId));
        using var cancellation = new CancellationTokenSource();

        var result = await useCase.ExecuteAsync(cancellation.Token);

        Assert.Equal([category], result);
        Assert.Equal(category.UserId, repository.ListedUserId);
        Assert.Equal(cancellation.Token, repository.ListCancellationToken);
    }

    private sealed class CategoryRepositoryStub : ICategoryRepository
    {
        public IReadOnlyCollection<Category> Categories { get; init; } = [];
        public Guid? ListedUserId { get; private set; }
        public CancellationToken ListCancellationToken { get; private set; }
        public Guid? SavedUserId { get; private set; }
        public Category? SavedCategory { get; private set; }

        public Task<IReadOnlyCollection<Category>> ListAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            ListedUserId = userId;
            ListCancellationToken = cancellationToken;
            return Task.FromResult(Categories);
        }

        public Task<Category?> FindAsync(
            Guid userId,
            Guid categoryId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<Category?>(null);

        public Task UpsertAsync(
            Guid userId,
            Category category,
            CancellationToken cancellationToken = default)
        {
            SavedUserId = userId;
            SavedCategory = category;
            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(
            Guid userId,
            Guid categoryId,
            CancellationToken cancellationToken = default)
            => Task.FromResult(false);
    }
}
