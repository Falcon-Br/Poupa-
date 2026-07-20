using Microsoft.AspNetCore.Mvc;
using PoupaPlus.Application.Health;

namespace PoupaPlus.Api.Controllers.V1;

[ApiController]
[Route("api/v1/health")]
public sealed class HealthController(GetHealthStatus getHealthStatus) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<HealthStatus>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HealthStatus>> Get(CancellationToken cancellationToken)
    {
        return Ok(await getHealthStatus.ExecuteAsync(cancellationToken));
    }
}
