using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Authentication;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Accounts;
using PoupaPlus.Domain.Finance;

namespace PoupaPlus.Tests.Application;

public sealed class AuthenticationUseCaseTests
{
    [Fact]
    public async Task Login_ValidatesTheStoredHashAndSeedsCategories()
    {
        var account = new Account(Guid.NewGuid(), "Ana", "ana@example.com", "hash", DateTimeOffset.UtcNow);
        var accounts = new AuthenticationRepositoryStub { Account = account };
        var categories = new CategoryRepositoryStub();
        var result = await new LoginAccount(accounts, categories, new PasswordHasherStub())
            .ExecuteAsync(new LoginAccountCommand(" ANA@EXAMPLE.COM ", "valid"));

        Assert.True(result.IsSuccess);
        Assert.Equal(account, result.Value);
        Assert.Equal(account.Id, categories.ListedUserId);
    }

    [Fact]
    public async Task PasswordResetForUnknownAccount_ReturnsTheExpectedInternalResult()
    {
        var repository = new AuthenticationRepositoryStub();
        var useCase = new RequestPasswordReset(
            repository,
            new RecoveryTokenHasherStub(),
            new TokenGeneratorStub(),
            new ClockStub());

        var result = await useCase.ExecuteAsync(new RequestPasswordResetCommand("unknown@example.com"));

        Assert.True(result.IsFailure);
        Assert.Equal("ACCOUNT_NOT_FOUND", result.Error.Code);
        Assert.Equal(Guid.Empty, repository.SavedResetUserId);
    }

    [Fact]
    public async Task ConfirmReset_RejectsWeakPasswordBeforePersistence()
    {
        var repository = new AuthenticationRepositoryStub();
        var result = await new ConfirmPasswordReset(repository, new PasswordHasherStub(), new RecoveryTokenHasherStub())
            .ExecuteAsync(new ConfirmPasswordResetCommand("ana@example.com", "token", "123"));

        Assert.True(result.IsFailure);
        Assert.Equal("WEAK_PASSWORD", result.Error.Code);
        Assert.False(repository.ConsumeCalled);
    }

    private sealed class ClockStub : IClock
    {
        public DateTimeOffset UtcNow => new(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);
    }

    private sealed class PasswordHasherStub : IPasswordHasher
    {
        public string Hash(string password, string normalizedEmail) => "hash";
        public bool Verify(string password, string normalizedEmail, string passwordHash) => password == "valid";
        public bool NeedsRehash(string passwordHash) => false;
    }

    private sealed class TokenGeneratorStub : IRecoveryTokenGenerator
    {
        public string Generate() => "token";
    }

    private sealed class RecoveryTokenHasherStub : IRecoveryTokenHasher
    {
        public string Hash(string token) => "token-hash";
    }

    private sealed class AuthenticationRepositoryStub : IAuthenticationRepository
    {
        public Account? Account { get; init; }
        public bool ConsumeCalled { get; private set; }
        public Guid? SavedResetUserId { get; private set; }
        public Task<Account> UpsertLocalIdentityAsync(Guid? requestedId, string name, string normalizedEmail, CancellationToken cancellationToken = default)
            => Task.FromResult(Account!);
        public Task<Account?> RegisterAsync(Account account, CancellationToken cancellationToken = default)
            => Task.FromResult<Account?>(account);
        public Task<Account?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
            => Task.FromResult(Account);
        public Task<bool> UpgradePasswordHashAsync(Guid userId, string currentPasswordHash, string newPasswordHash, CancellationToken cancellationToken = default)
            => Task.FromResult(true);
        public Task<IReadOnlyCollection<Account>> ListAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<Account>>(Account is null ? [] : [Account]);
        public Task SavePasswordResetTokenAsync(Guid userId, string tokenHash, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
        {
            SavedResetUserId = userId;
            return Task.CompletedTask;
        }
        public Task<bool> ConsumePasswordResetAsync(string normalizedEmail, string tokenHash, string newPasswordHash, CancellationToken cancellationToken = default)
        {
            ConsumeCalled = true;
            return Task.FromResult(true);
        }
    }

    private sealed class CategoryRepositoryStub : ICategoryRepository
    {
        public Guid? ListedUserId { get; private set; }
        public Task<IReadOnlyCollection<Category>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            ListedUserId = userId;
            return Task.FromResult<IReadOnlyCollection<Category>>([]);
        }
        public Task<Category?> FindAsync(Guid userId, Guid categoryId, CancellationToken cancellationToken = default) => Task.FromResult<Category?>(null);
        public Task UpsertAsync(Guid userId, Category category, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<bool> DeleteAsync(Guid userId, Guid categoryId, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }
}
