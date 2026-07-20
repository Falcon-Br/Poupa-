using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PoupaPlus.Application.PredictableIncomes;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/predictable-incomes")]
public sealed class PredictableIncomesController(
    ListPredictableIncomes listIncomes,
    CreatePredictableIncome createIncome) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<PredictableIncome>>> List(CancellationToken cancellationToken)
        => Ok(await listIncomes.ExecuteAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<PredictableIncome>> Create(
        [FromBody] global::CreatePredictableIncomeRequest request,
        CancellationToken cancellationToken)
    {
        var result = await createIncome.ExecuteAsync(
            new CreatePredictableIncomeCommand(request.Id, request.Description, request.Amount),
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

        return Created($"/api/v1/predictable-incomes/{result.Value.Id}", result.Value);
    }
}
