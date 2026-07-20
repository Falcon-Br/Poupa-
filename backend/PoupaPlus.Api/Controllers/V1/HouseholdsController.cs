using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PoupaPlus.Application.Common;
using PoupaPlus.Application.Households;
using PoupaPlus.Domain.Households;

namespace PoupaPlus.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/households")]
public sealed class HouseholdsController(
    GetHousehold getHousehold,
    CreateHousehold createHousehold,
    ListHouseholdMembers listMembers,
    CreateHouseholdMember createMember,
    ChangeHouseholdMemberRole changeMemberRole,
    RemoveHouseholdMember removeMember) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<Household?>> Get(CancellationToken cancellationToken)
        => Ok(await getHousehold.ExecuteAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<Household>> Create(
        [FromBody] global::CreateHouseholdRequest request,
        CancellationToken cancellationToken)
    {
        var result = await createHousehold.ExecuteAsync(
            new CreateHouseholdCommand(request.Id, request.Name),
            cancellationToken);
        return result.IsSuccess
            ? Created($"/api/v1/households/{result.Value.Id}", result.Value)
            : Failure<Household>(result.Error);
    }

    [HttpGet("{householdId:guid}/members")]
    public async Task<ActionResult<IReadOnlyCollection<HouseholdMember>>> ListMembers(
        Guid householdId,
        CancellationToken cancellationToken)
        => Ok(await listMembers.ExecuteAsync(
            new ListHouseholdMembersQuery(householdId),
            cancellationToken));

    [HttpPost("{householdId:guid}/members")]
    public async Task<ActionResult<HouseholdMember>> CreateMember(
        Guid householdId,
        [FromBody] global::CreateHouseholdMemberRequest request,
        CancellationToken cancellationToken)
    {
        var result = await createMember.ExecuteAsync(
            new CreateHouseholdMemberCommand(
                householdId,
                request.Id,
                request.Name,
                request.Email,
                request.Role),
            cancellationToken);
        return result.IsSuccess
            ? Created($"/api/v1/households/{householdId}/members/{result.Value.Id}", result.Value)
            : Failure<HouseholdMember>(result.Error);
    }

    [HttpPatch("{householdId:guid}/members/{memberId:guid}/role")]
    public async Task<ActionResult<HouseholdMember>> ChangeMemberRole(
        Guid householdId,
        Guid memberId,
        [FromBody] global::ChangeHouseholdMemberRoleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await changeMemberRole.ExecuteAsync(
            new ChangeHouseholdMemberRoleCommand(householdId, memberId, request.Role),
            cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Failure<HouseholdMember>(result.Error);
    }

    [HttpDelete("{householdId:guid}/members/{memberId:guid}")]
    public async Task<IActionResult> RemoveMember(
        Guid householdId,
        Guid memberId,
        CancellationToken cancellationToken)
    {
        var result = await removeMember.ExecuteAsync(
            new RemoveHouseholdMemberCommand(householdId, memberId),
            cancellationToken);
        return result.IsSuccess
            ? NoContent()
            : Failure(result.Error);
    }

    private ActionResult<T> Failure<T>(ApplicationError error)
        => error.Type == ApplicationErrorType.NotFound
            ? NotFound(ToProblem(error, StatusCodes.Status404NotFound))
            : BadRequest(ToProblem(error, StatusCodes.Status400BadRequest));

    private IActionResult Failure(ApplicationError error)
        => error.Type == ApplicationErrorType.NotFound
            ? NotFound(ToProblem(error, StatusCodes.Status404NotFound))
            : BadRequest(ToProblem(error, StatusCodes.Status400BadRequest));

    private static ProblemDetails ToProblem(ApplicationError error, int status)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = status == StatusCodes.Status404NotFound ? "Resource not found" : "Request validation failed",
            Detail = error.Message,
            Type = $"https://httpstatuses.com/{status}"
        };
        problem.Extensions["code"] = error.Code;
        return problem;
    }
}
