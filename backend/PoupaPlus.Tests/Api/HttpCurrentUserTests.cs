using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using PoupaPlus.Api.Authentication;

namespace PoupaPlus.Tests.Api;

public sealed class HttpCurrentUserTests
{
    [Fact]
    public void AuthenticatedPrincipalExposesOnlyServerClaimIdentity()
    {
        var userId = Guid.NewGuid();
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
                SessionAuthentication.Scheme))
        };
        var currentUser = new HttpCurrentUser(new HttpContextAccessor { HttpContext = context });

        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal(userId, currentUser.UserId);
    }

    [Fact]
    public void AnonymousOrMalformedPrincipalCannotSupplyIdentity()
    {
        var context = new DefaultHttpContext();
        var currentUser = new HttpCurrentUser(new HttpContextAccessor { HttpContext = context });

        Assert.False(currentUser.IsAuthenticated);
        Assert.Throws<InvalidOperationException>(() => currentUser.UserId);

        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "not-a-guid")],
            SessionAuthentication.Scheme));
        Assert.Throws<InvalidOperationException>(() => currentUser.UserId);
    }
}
