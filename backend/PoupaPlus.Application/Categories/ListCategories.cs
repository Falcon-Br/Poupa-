using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Application.Categories;

public sealed class ListCategories(
    ICategoryRepository categoryRepository,
    ICurrentUser currentUser)
{
    public Task<IReadOnlyCollection<Category>> ExecuteAsync(
        CancellationToken cancellationToken = default)
        => categoryRepository.ListAsync(currentUser.UserId, cancellationToken);
}
