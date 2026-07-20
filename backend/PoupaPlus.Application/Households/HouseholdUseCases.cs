using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Common;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Households;

namespace PoupaPlus.Application.Households;

public sealed record ListHouseholdMembersQuery(Guid HouseholdId);
public sealed record CreateHouseholdCommand(Guid? Id, string Name);
public sealed record CreateHouseholdMemberCommand(
    Guid HouseholdId,
    Guid? Id,
    string? Name,
    string? Email,
    string Role);
public sealed record ChangeHouseholdMemberRoleCommand(Guid HouseholdId, Guid MemberId, string Role);
public sealed record RemoveHouseholdMemberCommand(Guid HouseholdId, Guid MemberId);

public sealed class GetHousehold(IHouseholdRepository householdRepository, ICurrentUser currentUser)
{
    public Task<Household?> ExecuteAsync(CancellationToken cancellationToken = default)
        => householdRepository.FindOwnedAsync(currentUser.UserId, cancellationToken);
}

public sealed class ListHouseholdMembers(
    IHouseholdRepository householdRepository,
    ICurrentUser currentUser)
{
    public Task<IReadOnlyCollection<HouseholdMember>> ExecuteAsync(
        ListHouseholdMembersQuery query,
        CancellationToken cancellationToken = default)
        => householdRepository.ListMembersAsync(currentUser.UserId, query.HouseholdId, cancellationToken);
}

public sealed class CreateHousehold(
    IHouseholdRepository householdRepository,
    IClock clock,
    ICurrentUser currentUser)
{
    public async Task<Result<Household>> ExecuteAsync(
        CreateHouseholdCommand command,
        CancellationToken cancellationToken = default)
    {
        var name = command.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return Invalid<Household>("INVALID_HOUSEHOLD", "Informe o nome do grupo.");
        }

        var userId = currentUser.UserId;
        var household = new Household(
            command.Id ?? Guid.NewGuid(),
            userId,
            name,
            clock.UtcNow);
        return Result<Household>.Success(await householdRepository.UpsertAsync(
            userId,
            household,
            cancellationToken));
    }

    private static Result<T> Invalid<T>(string code, string message)
        => Result<T>.Failure(new ApplicationError(code, message, ApplicationErrorType.Validation));
}

public sealed class CreateHouseholdMember(
    IHouseholdRepository householdRepository,
    IClock clock,
    ICurrentUser currentUser)
{
    public async Task<Result<HouseholdMember>> ExecuteAsync(
        CreateHouseholdMemberCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Name) || string.IsNullOrWhiteSpace(command.Email))
        {
            return HouseholdMemberPolicy.InvalidMember();
        }

        if (!HouseholdMemberPolicy.TryParseRole(command.Role, out var role))
        {
            return HouseholdMemberPolicy.InvalidRole();
        }

        var actorUserId = currentUser.UserId;
        if (!await householdRepository.CanManageMembersAsync(actorUserId, command.HouseholdId, cancellationToken))
        {
            return HouseholdMemberPolicy.NotFound();
        }

        var member = new HouseholdMember(
            command.Id ?? Guid.NewGuid(),
            command.HouseholdId,
            null,
            command.Name.Trim(),
            command.Email.Trim().ToLowerInvariant(),
            role,
            clock.UtcNow);
        return Result<HouseholdMember>.Success(await householdRepository.UpsertMemberAsync(
            actorUserId,
            member,
            cancellationToken));
    }
}

public sealed class ChangeHouseholdMemberRole(
    IHouseholdRepository householdRepository,
    ICurrentUser currentUser)
{
    public async Task<Result<HouseholdMember>> ExecuteAsync(
        ChangeHouseholdMemberRoleCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!HouseholdMemberPolicy.TryParseRole(command.Role, out var role))
        {
            return HouseholdMemberPolicy.InvalidRole();
        }

        var actorUserId = currentUser.UserId;
        var member = await householdRepository.FindMemberForManagementAsync(
            actorUserId,
            command.HouseholdId,
            command.MemberId,
            cancellationToken);
        if (member is null)
        {
            return HouseholdMemberPolicy.NotFound();
        }

        var household = await householdRepository.FindForMemberAsync(
            actorUserId,
            command.HouseholdId,
            cancellationToken);
        if (household is null)
        {
            return HouseholdMemberPolicy.NotFound();
        }

        if (member.UserId == household.OwnerUserId && role != HouseholdRole.Owner)
        {
            return HouseholdMemberPolicy.ImmutableOwner<HouseholdMember>();
        }

        return Result<HouseholdMember>.Success(await householdRepository.UpsertMemberAsync(
            actorUserId,
            member with { Role = role },
            cancellationToken));
    }
}

public sealed class RemoveHouseholdMember(
    IHouseholdRepository householdRepository,
    ICurrentUser currentUser)
{
    public async Task<Result<bool>> ExecuteAsync(
        RemoveHouseholdMemberCommand command,
        CancellationToken cancellationToken = default)
    {
        var actorUserId = currentUser.UserId;
        var member = await householdRepository.FindMemberForManagementAsync(
            actorUserId,
            command.HouseholdId,
            command.MemberId,
            cancellationToken);
        if (member is null)
        {
            return HouseholdMemberPolicy.NotFound<bool>();
        }

        var household = await householdRepository.FindForMemberAsync(
            actorUserId,
            command.HouseholdId,
            cancellationToken);
        if (household is null)
        {
            return HouseholdMemberPolicy.NotFound<bool>();
        }

        if (member.UserId == household.OwnerUserId)
        {
            return HouseholdMemberPolicy.ImmutableOwner<bool>();
        }

        var removed = await householdRepository.RemoveMemberAsync(
            actorUserId,
            command.HouseholdId,
            command.MemberId,
            cancellationToken);
        return removed
            ? Result<bool>.Success(true)
            : HouseholdMemberPolicy.NotFound<bool>();
    }
}

internal static class HouseholdMemberPolicy
{
    public static bool TryParseRole(string? value, out HouseholdRole role)
    {
        if (string.Equals(value, "owner", StringComparison.OrdinalIgnoreCase))
        {
            role = HouseholdRole.Owner;
            return true;
        }

        if (string.Equals(value, "member", StringComparison.OrdinalIgnoreCase))
        {
            role = HouseholdRole.Member;
            return true;
        }

        role = default;
        return false;
    }

    public static Result<HouseholdMember> InvalidMember()
        => Result<HouseholdMember>.Failure(new ApplicationError(
            "INVALID_MEMBER",
            "Informe nome e email do membro.",
            ApplicationErrorType.Validation));

    public static Result<HouseholdMember> InvalidRole()
        => Result<HouseholdMember>.Failure(new ApplicationError(
            "INVALID_HOUSEHOLD_ROLE",
            "Informe um papel familiar válido.",
            ApplicationErrorType.Validation));

    public static Result<HouseholdMember> NotFound()
        => NotFound<HouseholdMember>();

    public static Result<T> NotFound<T>()
        => Result<T>.Failure(new ApplicationError(
            "HOUSEHOLD_MEMBER_NOT_FOUND",
            "Grupo ou membro não encontrado.",
            ApplicationErrorType.NotFound));

    public static Result<T> ImmutableOwner<T>()
        => Result<T>.Failure(new ApplicationError(
            "HOUSEHOLD_OWNER_IMMUTABLE",
            "O proprietário principal não pode ser removido nem rebaixado.",
            ApplicationErrorType.Validation));
}
