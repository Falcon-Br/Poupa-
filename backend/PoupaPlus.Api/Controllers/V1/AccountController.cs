using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PoupaPlus.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/account")]
public sealed class AccountController : ControllerBase
{
    [HttpGet("me")]
    public ActionResult<AccountResponse> Me()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            !DateTimeOffset.TryParse(User.FindFirstValue(Authentication.SessionAuthentication.CreatedAtClaim), out var createdAt))
        {
            return Unauthorized();
        }

        return Ok(new AccountResponse(
            userId,
            User.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            createdAt));
    }
}
