using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PoupaPlus.Api.Security;
using PoupaPlus.Application.Sync;

namespace PoupaPlus.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/sync")]
public sealed class SyncController(PushSyncBatch pushSyncBatch) : ControllerBase
{
    [HttpPost("push")]
    [EnableRateLimiting(ApiRateLimitPolicies.Synchronization)]
    public async Task<ActionResult<PushSyncBatchResult>> Push(
        [FromBody] global::SyncPushRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Items.Count == 0)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Request validation failed",
                Detail = "Informe ao menos um item para sincronizar.",
                Type = "https://httpstatuses.com/400"
            };
            problem.Extensions["code"] = "EMPTY_SYNC_BATCH";
            return BadRequest(problem);
        }

        var result = await pushSyncBatch.ExecuteAsync(
            new PushSyncBatchCommand(request.Items.Select(ToCommand).ToArray()),
            cancellationToken);
        return Ok(result);
    }

    internal static SyncMutationCommand ToCommand(global::SyncPushItemRequest item)
        => new(item.QueueItemId, item.Entity, item.EntityId, item.Operation, item.Payload);
}
