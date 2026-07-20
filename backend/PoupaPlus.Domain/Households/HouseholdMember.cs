namespace PoupaPlus.Domain.Households;

public sealed record HouseholdMember(
    Guid Id,
    Guid HouseholdId,
    Guid? UserId,
    string Name,
    string Email,
    HouseholdRole Role,
    DateTimeOffset CreatedAt);

public enum HouseholdRole
{
    Owner,
    Member
}
