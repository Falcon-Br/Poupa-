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
    public async Task CreateCategory_RejectsInvalidColorWithoutPersistence()
    {
        var repository = new CategoryRepositoryStub();
        var useCase = new CreateCategory(repository, new CurrentUserStub(Guid.NewGuid()));

        var result = await useCase.ExecuteAsync(new CreateCategoryCommand(
            null,
            "Casa",
            "green",
            null));

        Assert.True(result.IsFailure);
        Assert.Equal("INVALID_CATEGORY", result.Error.Code);
        Assert.Equal("Informe uma cor válida.", result.Error.Message);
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

    [Fact]
    public async Task UpdateCategory_NormalizesAndPreservesOwnershipAndHouseholdScope()
    {
        var userId = Guid.NewGuid();
        var existing = new Category(Guid.NewGuid(), userId, "Casa", "#111111", Guid.NewGuid());
        var repository = new CategoryRepositoryStub { FoundCategory = existing };
        var useCase = new UpdateCategory(repository, new CurrentUserStub(userId));

        var result = await useCase.ExecuteAsync(
            new UpdateCategoryCommand(existing.Id, "  Moradia  ", "#176b5b"));

        Assert.True(result.IsSuccess);
        Assert.Equal("Moradia", result.Value.Name);
        Assert.Equal(existing.UserId, result.Value.UserId);
        Assert.Equal(existing.HouseholdId, result.Value.HouseholdId);
        Assert.Equal(result.Value, repository.UpdatedCategory);
    }

    [Fact]
    public async Task UpdateCategory_ReturnsNotFoundWithoutUpsertOutsideOwnerScope()
    {
        var repository = new CategoryRepositoryStub();
        var useCase = new UpdateCategory(repository, new CurrentUserStub(Guid.NewGuid()));

        var result = await useCase.ExecuteAsync(
            new UpdateCategoryCommand(Guid.NewGuid(), "Moradia", "#176b5b"));

        Assert.True(result.IsFailure);
        Assert.Equal("CATEGORY_NOT_FOUND", result.Error.Code);
        Assert.Null(repository.SavedCategory);
        Assert.Null(repository.UpdatedCategory);
    }

    [Theory]
    [InlineData(CategoryDeleteResult.Deleted, true, "")]
    [InlineData(CategoryDeleteResult.NotFound, false, "CATEGORY_NOT_FOUND")]
    [InlineData(CategoryDeleteResult.InUse, false, "CATEGORY_IN_USE")]
    public async Task DeleteCategory_MapsTheReferentialOutcome(
        CategoryDeleteResult repositoryResult,
        bool expectedSuccess,
        string expectedCode)
    {
        var userId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var repository = new CategoryRepositoryStub { DeleteResult = repositoryResult };
        var useCase = new DeleteCategory(repository, new CurrentUserStub(userId));

        var result = await useCase.ExecuteAsync(categoryId);

        Assert.Equal(expectedSuccess, result.IsSuccess);
        Assert.Equal(expectedCode, result.Error.Code);
        Assert.Equal(userId, repository.DeletedUserId);
        Assert.Equal(categoryId, repository.DeletedCategoryId);
    }

    private sealed class CategoryRepositoryStub : ICategoryRepository
    {
        public IReadOnlyCollection<Category> Categories { get; init; } = [];
        public Guid? ListedUserId { get; private set; }
        public CancellationToken ListCancellationToken { get; private set; }
        public Guid? SavedUserId { get; private set; }
        public Category? SavedCategory { get; private set; }
        public Category? UpdatedCategory { get; private set; }
        public bool UpdateResult { get; init; } = true;
        public Category? FoundCategory { get; init; }
        public CategoryDeleteResult DeleteResult { get; init; } = CategoryDeleteResult.NotFound;
        public Guid? DeletedUserId { get; private set; }
        public Guid? DeletedCategoryId { get; private set; }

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
            => Task.FromResult(FoundCategory?.Id == categoryId && FoundCategory.UserId == userId
                ? FoundCategory
                : null);

        public Task UpsertAsync(
            Guid userId,
            Category category,
            CancellationToken cancellationToken = default)
        {
            SavedUserId = userId;
            SavedCategory = category;
            return Task.CompletedTask;
        }

        public Task<bool> UpdateAsync(
            Guid userId,
            Category category,
            CancellationToken cancellationToken = default)
        {
            UpdatedCategory = category;
            return Task.FromResult(UpdateResult);
        }

        public Task<CategoryDeleteResult> DeleteAsync(
            Guid userId,
            Guid categoryId,
            CancellationToken cancellationToken = default)
        {
            DeletedUserId = userId;
            DeletedCategoryId = categoryId;
            return Task.FromResult(DeleteResult);
        }
    }
}
