using PoupaPlus.Domain.Accounts;

namespace PoupaPlus.Application.Authentication;

public interface IPasswordHasher
{
    string Hash(string password, string normalizedEmail);
    bool Verify(string password, string normalizedEmail, string passwordHash);
    bool NeedsRehash(string passwordHash);
}

public interface IRecoveryTokenGenerator
{
    string Generate();
}

public interface IRecoveryTokenHasher
{
    string Hash(string token);
}

public interface IAuthenticationRepository
{
    Task<Account> UpsertLocalIdentityAsync(
        Guid? requestedId,
        string name,
        string normalizedEmail,
        CancellationToken cancellationToken = default);
    Task<Account?> RegisterAsync(Account account, CancellationToken cancellationToken = default);
    Task<Account?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<bool> UpgradePasswordHashAsync(
        Guid userId,
        string currentPasswordHash,
        string newPasswordHash,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<Account>> ListAsync(CancellationToken cancellationToken = default);
    Task SavePasswordResetTokenAsync(
        Guid userId,
        string tokenHash,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);
    Task<bool> ConsumePasswordResetAsync(
        string normalizedEmail,
        string tokenHash,
        string newPasswordHash,
        CancellationToken cancellationToken = default);
}
