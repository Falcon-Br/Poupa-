using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PoupaPlus.Application.Categories;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/categories")]
public sealed class CategoriesController(
    ListCategories listCategories,
    CreateCategory createCategory) : ControllerBase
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

        if (result.IsFailure)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Request validation failed",
                Detail = result.Error.Message,
                Type = "https://httpstatuses.com/400"
            };
            problem.Extensions["code"] = result.Error.Code;
            return BadRequest(problem);
        }

        return Created($"/api/v1/categories/{result.Value.Id}", result.Value);
    }
}
