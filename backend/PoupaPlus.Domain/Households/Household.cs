namespace PoupaPlus.Domain.Households;

public sealed record Household(
    Guid Id,
    Guid OwnerUserId,
    string Name,
    DateTimeOffset CreatedAt);
