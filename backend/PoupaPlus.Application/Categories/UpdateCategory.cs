using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Common;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Application.Categories;

public sealed class UpdateCategory(
    ICategoryRepository categoryRepository,
    ICurrentUser currentUser)
{
    public async Task<Result<Category>> ExecuteAsync(
        UpdateCategoryCommand command,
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
        var existing = await categoryRepository.FindAsync(userId, command.Id, cancellationToken);
        if (existing is null)
        {
            return Result<Category>.Failure(new ApplicationError(
                "CATEGORY_NOT_FOUND",
                "Categoria não encontrada.",
                ApplicationErrorType.NotFound));
        }

        var category = existing with
        {
            Name = name,
            Color = command.Color
        };
        if (!await categoryRepository.UpdateAsync(userId, category, cancellationToken))
        {
            return Result<Category>.Failure(new ApplicationError(
                "CATEGORY_NOT_FOUND",
                "Categoria não encontrada.",
                ApplicationErrorType.NotFound));
        }

        return Result<Category>.Success(category);
    }
}
