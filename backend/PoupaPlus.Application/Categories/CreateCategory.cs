using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Common;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Application.Categories;

public sealed class CreateCategory(
    ICategoryRepository categoryRepository,
    ICurrentUser currentUser)
{
    public async Task<Result<Category>> ExecuteAsync(
        CreateCategoryCommand command,
        CancellationToken cancellationToken = default)
    {
        var name = command.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result<Category>.Failure(new ApplicationError(
                "INVALID_CATEGORY",
                "Informe o nome da categoria.",
                ApplicationErrorType.Validation));
        }

        if (!CategoryInputValidation.IsValidColor(command.Color))
        {
            return Result<Category>.Failure(new ApplicationError(
                "INVALID_CATEGORY",
                "Informe uma cor válida.",
                ApplicationErrorType.Validation));
        }

        var userId = currentUser.UserId;
        var category = new Category(
            command.Id ?? Guid.NewGuid(),
            userId,
            name,
            command.Color,
            command.HouseholdId);

        await categoryRepository.UpsertAsync(userId, category, cancellationToken);
        return Result<Category>.Success(category);
    }
}
