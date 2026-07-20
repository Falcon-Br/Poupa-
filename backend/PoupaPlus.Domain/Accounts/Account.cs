namespace PoupaPlus.Domain.Accounts;

public sealed record Account(
    Guid Id,
    string Name,
    string Email,
    string? PasswordHash,
    DateTimeOffset CreatedAt);
