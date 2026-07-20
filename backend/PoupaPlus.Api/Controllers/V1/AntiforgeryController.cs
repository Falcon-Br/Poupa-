using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PoupaPlus.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/auth/antiforgery")]
public sealed class AntiforgeryController(IAntiforgery antiforgery) : ControllerBase
{
    [HttpGet]
    public ActionResult<AntiforgeryTokenResponse> Issue()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new AntiforgeryTokenResponse(tokens.RequestToken!));
    }
}

public sealed record AntiforgeryTokenResponse(string Token);
