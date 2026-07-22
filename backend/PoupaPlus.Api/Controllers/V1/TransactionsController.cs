using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PoupaPlus.Application.Common;
using PoupaPlus.Application.Transactions;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/transactions")]
public sealed class TransactionsController(
    ListTransactions listTransactions,
    CreateTransaction createTransaction,
    DeleteTransactions deleteTransactions) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<TransactionPage>> List(
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken cancellationToken)
    {
        var result = await listTransactions.ExecuteAsync(
            new ListTransactionsQuery(page, pageSize, year, month),
            cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(ToProblem(result.Error));
    }

    [HttpPost]
    public async Task<ActionResult<TransactionRecord>> Create(
        [FromBody] global::CreateTransactionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await createTransaction.ExecuteAsync(ToCommand(request), cancellationToken);
        return result.IsSuccess
            ? Created($"/api/v1/transactions/{result.Value.Id}", result.Value)
            : BadRequest(ToProblem(result.Error));
    }

    [HttpDelete]
    public async Task<ActionResult<DeleteTransactionsResult>> Delete(
        [FromBody] global::DeleteTransactionsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await deleteTransactions.ExecuteAsync(
            new DeleteTransactionsCommand(request.TransactionIds),
            cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(ToProblem(result.Error));
    }

    internal static CreateTransactionCommand ToCommand(global::CreateTransactionRequest request)
        => new(
            request.Id,
            request.Kind,
            request.Description,
            request.Amount,
            request.CategoryId,
            request.OccurredAt,
            request.Details);

    private static ProblemDetails ToProblem(ApplicationError error)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Request validation failed",
            Detail = error.Message,
            Type = "https://httpstatuses.com/400"
        };
        problem.Extensions["code"] = error.Code;
        return problem;
    }
}
