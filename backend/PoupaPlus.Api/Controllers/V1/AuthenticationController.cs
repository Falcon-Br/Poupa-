using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PoupaPlus.Api.Security;
using PoupaPlus.Api.Authentication;
using PoupaPlus.Application.Authentication;
using PoupaPlus.Application.Common;
using PoupaPlus.Domain.Accounts;

namespace PoupaPlus.Api.Controllers.V1;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthenticationController(
    RegisterAccount registerAccount,
    LoginAccount loginAccount,
    StartAccountSession startAccountSession,
    EndAccountSession endAccountSession,
    RequestPasswordReset requestPasswordReset,
    ConfirmPasswordReset confirmPasswordReset,
    global::PasswordResetEmailSender emailSender,
    ILogger<AuthenticationController> logger) : ControllerBase
{
    [HttpPost("register")]
    [EnableRateLimiting(ApiRateLimitPolicies.Registration)]
    public async Task<ActionResult<AccountResponse>> Register(
        [FromBody] global::RegisterAccountRequest request,
        CancellationToken cancellationToken)
    {
        var result = await registerAccount.ExecuteAsync(
            new RegisterAccountCommand(request.Id, request.Name, request.Email, request.Password),
            cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Type == ApplicationErrorType.Conflict
                ? Conflict(ToProblem(result.Error, StatusCodes.Status409Conflict))
                : BadRequest(ToProblem(result.Error, StatusCodes.Status400BadRequest));
        }

        await SignInAsync(result.Value, cancellationToken);
        return Created("/api/v1/account/me", AccountResponse.From(result.Value));
    }

    [HttpPost("login")]
    [EnableRateLimiting(ApiRateLimitPolicies.Login)]
    public async Task<ActionResult<AccountResponse>> Login(
        [FromBody] global::LoginAccountRequest request,
        CancellationToken cancellationToken)
    {
        var result = await loginAccount.ExecuteAsync(
            new LoginAccountCommand(request.Email, request.Password),
            cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Type == ApplicationErrorType.Unauthorized
                ? Unauthorized(ToProblem(result.Error, StatusCodes.Status401Unauthorized))
                : BadRequest(ToProblem(result.Error, StatusCodes.Status400BadRequest));
        }

        await SignInAsync(result.Value, cancellationToken);
        return Ok(AccountResponse.From(result.Value));
    }


    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (SessionAuthentication.TryGetIdentity(User, out var userId, out var sessionId))
        {
            await endAccountSession.ExecuteAsync(sessionId, userId, cancellationToken);
        }

        await HttpContext.SignOutAsync(SessionAuthentication.Scheme);
        return NoContent();
    }
    [HttpPost("password-reset")]
    [EnableRateLimiting(ApiRateLimitPolicies.Recovery)]
    public async Task<ActionResult<global::PasswordResetResponse>> RequestReset(
        [FromBody] global::PasswordResetRequest request,
        CancellationToken cancellationToken)
    {
        var result = await requestPasswordReset.ExecuteAsync(
            new RequestPasswordResetCommand(request.Email),
            cancellationToken);
        if (result.IsSuccess)
        {
            await emailSender.SendAsync(result.Value.NormalizedEmail, result.Value.Token, logger);
        }
        else if (result.Error.Type != ApplicationErrorType.NotFound)
        {
            return BadRequest(ToProblem(result.Error, StatusCodes.Status400BadRequest));
        }

        return Ok(new global::PasswordResetResponse(
            "Se o email existir, enviaremos as instruções de recuperação."));
    }

    [HttpPost("password-reset/confirm")]
    [EnableRateLimiting(ApiRateLimitPolicies.Recovery)]
    public async Task<ActionResult<global::PasswordResetResponse>> ConfirmReset(
        [FromBody] global::PasswordResetConfirmRequest request,
        CancellationToken cancellationToken)
    {
        var result = await confirmPasswordReset.ExecuteAsync(
            new ConfirmPasswordResetCommand(request.Email, request.Token, request.NewPassword),
            cancellationToken);
        return result.IsSuccess
            ? Ok(new global::PasswordResetResponse("Senha alterada com sucesso."))
            : BadRequest(ToProblem(result.Error, StatusCodes.Status400BadRequest));
    }

    private async Task SignInAsync(Account account, CancellationToken cancellationToken)
    {
        var session = await startAccountSession.ExecuteAsync(account.Id, cancellationToken);
        await HttpContext.SignInAsync(
            SessionAuthentication.Scheme,
            SessionAuthentication.CreatePrincipal(account, session),
            new AuthenticationProperties
            {
                AllowRefresh = true,
                IsPersistent = true,
                IssuedUtc = session.CreatedAt,
                ExpiresUtc = session.ExpiresAt
            });
    }

    private static ProblemDetails ToProblem(ApplicationError error, int status)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = status == StatusCodes.Status401Unauthorized
                ? "Authentication required"
                : "Request validation failed",
            Detail = error.Message,
            Type = $"https://httpstatuses.com/{status}"
        };
        problem.Extensions["code"] = error.Code;
        return problem;
    }
}

public sealed record AccountResponse(Guid Id, string Name, string Email, DateTimeOffset CreatedAt)
{
    public static AccountResponse From(Account account)
        => new(account.Id, account.Name, account.Email, account.CreatedAt);
}
