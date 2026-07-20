using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PoupaPlus.Api.Controllers.V1;
using PoupaPlus.Application.Categories;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Tests.TestDoubles;

namespace PoupaPlus.Tests.Api;

public sealed class CategoriesControllerTests
{
    [Fact]
    public async Task Create_ReturnsVersionedLocationForAValidRequest()
    {
        var repository = new CategoryRepositoryStub();
        var controller = CreateController(repository, Guid.NewGuid());
        var request = new global::CreateCategoryRequest(
            null,
            "Casa",
            "#176b5b",
            null);

        var response = await controller.Create(request, CancellationToken.None);

        var created = Assert.IsType<CreatedResult>(response.Result);
        var category = Assert.IsType<Category>(created.Value);
        Assert.Equal($"/api/v1/categories/{category.Id}", created.Location);
        Assert.Equal(category, repository.SavedCategory);
    }

    [Fact]
    public async Task Create_MapsApplicationValidationToProblemDetails()
    {
        var controller = CreateController(new CategoryRepositoryStub(), Guid.NewGuid());
        var request = new global::CreateCategoryRequest(
            null,
            "   ",
            "#176b5b",
            null);

        var response = await controller.Create(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(response.Result);
        var problem = Assert.IsType<ProblemDetails>(badRequest.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
        Assert.Equal("INVALID_CATEGORY", problem.Extensions["code"]);
    }

    [Fact]
    public async Task List_ReturnsTheAuthenticatedUsersApplicationResult()
    {
        var userId = Guid.NewGuid();
        var category = new Category(Guid.NewGuid(), userId, "Casa", "#176b5b");
        var repository = new CategoryRepositoryStub { Categories = [category] };
        var controller = CreateController(repository, userId);

        var response = await controller.List(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal([category], Assert.IsAssignableFrom<IReadOnlyCollection<Category>>(ok.Value));
    }

    private static CategoriesController CreateController(ICategoryRepository repository, Guid userId)
    {
        var currentUser = new CurrentUserStub(userId);
        return new CategoriesController(
            new ListCategories(repository, currentUser),
            new CreateCategory(repository, currentUser));
    }

    private sealed class CategoryRepositoryStub : ICategoryRepository
    {
        public IReadOnlyCollection<Category> Categories { get; init; } = [];
        public Category? SavedCategory { get; private set; }

        public Task<IReadOnlyCollection<Category>> ListAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Categories);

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
