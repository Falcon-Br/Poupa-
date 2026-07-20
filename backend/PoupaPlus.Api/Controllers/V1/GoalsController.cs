using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PoupaPlus.Application.Goals;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/goals")]
public sealed class GoalsController(ListGoals listGoals, CreateGoal createGoal) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<Goal>>> List(CancellationToken cancellationToken)
        => Ok(await listGoals.ExecuteAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<Goal>> Create(
        [FromBody] global::CreateGoalRequest request,
        CancellationToken cancellationToken)
    {
        var result = await createGoal.ExecuteAsync(
            new CreateGoalCommand(
                request.Id,
                request.Kind,
                request.Name,
                request.TargetAmount,
                request.CurrentAmount,
                request.HouseholdId),
            cancellationToken);

        return result.IsSuccess
            ? Created($"/api/v1/goals/{result.Value.Id}", result.Value)
            : BadRequest(ToProblem(result.Error.Code, result.Error.Message));
    }

    private static ProblemDetails ToProblem(string code, string detail)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Request validation failed",
            Detail = detail,
            Type = "https://httpstatuses.com/400"
        };
        problem.Extensions["code"] = code;
        return problem;
    }
}
