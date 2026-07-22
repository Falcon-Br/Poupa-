using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PoupaPlus.Application.Finance;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1")]
public sealed class FinanceController(
    GetMonthlyFinancialSummary getMonthlySummary,
    GetNextMonthProjection getProjection) : ControllerBase
{
    [HttpGet("summaries/monthly")]
    public async Task<ActionResult<MonthlyFinancialSummary>> GetMonthly(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        var result = await getMonthlySummary.ExecuteAsync(
            new GetMonthlySummaryQuery(year, month),
            cancellationToken);
        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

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

    [HttpGet("projections/next-month")]
    public async Task<ActionResult<MonthlySummary>> GetNextMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        var result = await getProjection.ExecuteAsync(
            new GetNextMonthProjectionQuery(year, month),
            cancellationToken);
        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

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
}
