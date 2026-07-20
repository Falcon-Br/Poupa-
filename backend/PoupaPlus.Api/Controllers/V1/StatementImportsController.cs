using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PoupaPlus.Application.Transactions;

namespace PoupaPlus.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/imports/statement")]
public sealed class StatementImportsController(ImportStatement importStatement) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ImportStatementResult>> Import(
        [FromBody] global::StatementImportRequest request,
        CancellationToken cancellationToken)
    {
        var result = await importStatement.ExecuteAsync(
            new ImportStatementCommand(request.Transactions.Select(TransactionsController.ToCommand).ToArray()),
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
