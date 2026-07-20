using System.Security.Claims;
using PoupaPlus.Application.Abstractions;

namespace PoupaPlus.Api.Authentication;

public sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid UserId
    {
        get
        {
            if (IsAuthenticated &&
                Guid.TryParse(Principal!.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            {
                return userId;
            }

            throw new InvalidOperationException("The current request does not contain a valid authenticated user.");
        }
    }
}
