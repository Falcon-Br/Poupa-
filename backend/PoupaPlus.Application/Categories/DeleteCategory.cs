using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Common;
using PoupaPlus.Application.Persistence;

namespace PoupaPlus.Application.Categories;

public sealed class DeleteCategory(
    ICategoryRepository categoryRepository,
    ICurrentUser currentUser)
{
    public async Task<Result> ExecuteAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        var outcome = await categoryRepository.DeleteAsync(
            currentUser.UserId,
            categoryId,
            cancellationToken);

        return outcome switch
        {
            CategoryDeleteResult.Deleted => Result.Success(),
            CategoryDeleteResult.InUse => Result.Failure(new ApplicationError(
                "CATEGORY_IN_USE",
                "A categoria está em uso por transações ou orçamentos e não pode ser excluída.",
                ApplicationErrorType.Conflict)),
            _ => Result.Failure(new ApplicationError(
                "CATEGORY_NOT_FOUND",
                "Categoria não encontrada.",
                ApplicationErrorType.NotFound))
        };
    }
}
