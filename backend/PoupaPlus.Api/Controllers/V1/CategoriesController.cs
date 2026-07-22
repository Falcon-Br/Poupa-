using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PoupaPlus.Application.Categories;
using PoupaPlus.Application.Common;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/categories")]
public sealed class CategoriesController(
    ListCategories listCategories,
    CreateCategory createCategory,
    UpdateCategory updateCategory,
    DeleteCategory deleteCategory) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyCollection<Category>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<Category>>> List(CancellationToken cancellationToken)
        => Ok(await listCategories.ExecuteAsync(cancellationToken));

    [HttpPost]
    [ProducesResponseType<Category>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Category>> Create(
        [FromBody] global::CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await createCategory.ExecuteAsync(
            new CreateCategoryCommand(request.Id, request.Name, request.Color, request.HouseholdId),
            cancellationToken);

        return result.IsSuccess
            ? Created($"/api/v1/categories/{result.Value.Id}", result.Value)
            : ToActionResult<Category>(result.Error);
    }

    [HttpPut("{categoryId:guid}")]
    [ProducesResponseType<Category>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Category>> Update(
        Guid categoryId,
        [FromBody] global::UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await updateCategory.ExecuteAsync(
            new UpdateCategoryCommand(categoryId, request.Name, request.Color),
            cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToActionResult<Category>(result.Error);
    }

    [HttpDelete("{categoryId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid categoryId, CancellationToken cancellationToken)
    {
        var result = await deleteCategory.ExecuteAsync(categoryId, cancellationToken);
        return result.IsSuccess ? NoContent() : ToActionResult(result.Error);
    }

    private ActionResult<T> ToActionResult<T>(ApplicationError error)
        => ToActionResult(error);

    private ActionResult ToActionResult(ApplicationError error)
    {
        var status = error.Type switch
        {
            ApplicationErrorType.NotFound => StatusCodes.Status404NotFound,
            ApplicationErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };
        var title = status switch
        {
            StatusCodes.Status404NotFound => "Resource not found",
            StatusCodes.Status409Conflict => "Resource conflict",
            _ => "Request validation failed"
        };
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = error.Message,
            Type = $"https://httpstatuses.com/{status}"
        };
        problem.Extensions["code"] = error.Code;
        return status switch
        {
            StatusCodes.Status404NotFound => NotFound(problem),
            StatusCodes.Status409Conflict => Conflict(problem),
            _ => BadRequest(problem)
        };
    }
}
