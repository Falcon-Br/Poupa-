using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Common;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Accounts;

namespace PoupaPlus.Application.Authentication;

public sealed record LocalSignInCommand(Guid? Id, string Name, string Email);
public sealed record RegisterAccountCommand(Guid? Id, string Name, string Email, string Password);
public sealed record LoginAccountCommand(string Email, string Password);
public sealed record RequestPasswordResetCommand(string Email);
public sealed record ConfirmPasswordResetCommand(string Email, string Token, string NewPassword);
public sealed record PasswordResetChallenge(string NormalizedEmail, string Token);

public sealed class LocalSignIn(
    IAuthenticationRepository authenticationRepository,
    ICategoryRepository categoryRepository)
{
    public async Task<Result<Account>> ExecuteAsync(
        LocalSignInCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Name) || string.IsNullOrWhiteSpace(command.Email))
        {
            return Invalid<Account>("INVALID_LOGIN", "Informe nome e email.");
        }

        var account = await authenticationRepository.UpsertLocalIdentityAsync(
            command.Id,
            command.Name.Trim(),
            NormalizeEmail(command.Email),
            cancellationToken);
        await categoryRepository.ListAsync(account.Id, cancellationToken);
        return Result<Account>.Success(account);
    }

    private static Result<T> Invalid<T>(string code, string message)
        => Result<T>.Failure(new ApplicationError(code, message, ApplicationErrorType.Validation));

    internal static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}

public sealed class RegisterAccount(
    IAuthenticationRepository authenticationRepository,
    ICategoryRepository categoryRepository,
    IPasswordHasher passwordHasher)
{
    public async Task<Result<Account>> ExecuteAsync(
        RegisterAccountCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Name) ||
            string.IsNullOrWhiteSpace(command.Email) ||
            string.IsNullOrWhiteSpace(command.Password))
        {
            return Failure("INVALID_REGISTER", "Informe nome, email e senha.", ApplicationErrorType.Validation);
        }

        var email = LocalSignIn.NormalizeEmail(command.Email);
        var account = new Account(
            command.Id ?? Guid.NewGuid(),
            command.Name.Trim(),
            email,
            passwordHasher.Hash(command.Password, email),
            DateTimeOffset.MinValue);
        var registered = await authenticationRepository.RegisterAsync(account, cancellationToken);
        if (registered is null)
        {
            return Failure("EMAIL_ALREADY_REGISTERED", "Email já cadastrado.", ApplicationErrorType.Conflict);
        }

        await categoryRepository.ListAsync(registered.Id, cancellationToken);
        return Result<Account>.Success(registered);
    }

    private static Result<Account> Failure(string code, string message, ApplicationErrorType type)
        => Result<Account>.Failure(new ApplicationError(code, message, type));
}

public sealed class LoginAccount(
    IAuthenticationRepository authenticationRepository,
    ICategoryRepository categoryRepository,
    IPasswordHasher passwordHasher)
{
    public async Task<Result<Account>> ExecuteAsync(
        LoginAccountCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrWhiteSpace(command.Password))
        {
            return Invalid("INVALID_LOGIN", "Informe email e senha.", ApplicationErrorType.Validation);
        }

        var email = LocalSignIn.NormalizeEmail(command.Email);
        var account = await authenticationRepository.FindByEmailAsync(email, cancellationToken);
        if (account?.PasswordHash is null || !passwordHasher.Verify(command.Password, email, account.PasswordHash))
        {
            return Invalid("INVALID_CREDENTIALS", "Email ou senha inválidos.", ApplicationErrorType.Unauthorized);
        }
        if (passwordHasher.NeedsRehash(account.PasswordHash))
        {
            var upgradedHash = passwordHasher.Hash(command.Password, email);
            if (!await authenticationRepository.UpgradePasswordHashAsync(
                    account.Id,
                    account.PasswordHash,
                    upgradedHash,
                    cancellationToken))
            {
                var refreshed = await authenticationRepository.FindByEmailAsync(email, cancellationToken);
                if (refreshed?.PasswordHash is null || !passwordHasher.Verify(command.Password, email, refreshed.PasswordHash))
                {
                    return Invalid("INVALID_CREDENTIALS", "Email ou senha inválidos.", ApplicationErrorType.Unauthorized);
                }

                account = refreshed;
            }
            else
            {
                account = account with { PasswordHash = upgradedHash };
            }
        }

        await categoryRepository.ListAsync(account.Id, cancellationToken);
        return Result<Account>.Success(account);
    }

    private static Result<Account> Invalid(string code, string message, ApplicationErrorType type)
        => Result<Account>.Failure(new ApplicationError(code, message, type));
}

public sealed class RequestPasswordReset(
    IAuthenticationRepository authenticationRepository,
    IRecoveryTokenHasher tokenHasher,
    IRecoveryTokenGenerator tokenGenerator,
    IClock clock)
{
    public async Task<Result<PasswordResetChallenge>> ExecuteAsync(
        RequestPasswordResetCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Email))
        {
            return Failure("INVALID_EMAIL", "Informe um email válido.", ApplicationErrorType.Validation);
        }

        var email = LocalSignIn.NormalizeEmail(command.Email);
        var account = await authenticationRepository.FindByEmailAsync(email, cancellationToken);
        var token = tokenGenerator.Generate();
        var tokenHash = tokenHasher.Hash(token);
        await authenticationRepository.SavePasswordResetTokenAsync(
            account?.Id ?? Guid.Empty,
            tokenHash,
            clock.UtcNow.AddMinutes(30),
            cancellationToken);

        if (account is null)
        {
            return Failure("ACCOUNT_NOT_FOUND", "Conta não encontrada para este email.", ApplicationErrorType.NotFound);
        }

        return Result<PasswordResetChallenge>.Success(new PasswordResetChallenge(email, token));
    }

    private static Result<PasswordResetChallenge> Failure(string code, string message, ApplicationErrorType type)
        => Result<PasswordResetChallenge>.Failure(new ApplicationError(code, message, type));
}

public sealed class ConfirmPasswordReset(
    IAuthenticationRepository authenticationRepository,
    IPasswordHasher passwordHasher,
    IRecoveryTokenHasher tokenHasher)
{
    public async Task<Result> ExecuteAsync(
        ConfirmPasswordResetCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Email) ||
            string.IsNullOrWhiteSpace(command.Token) ||
            string.IsNullOrWhiteSpace(command.NewPassword))
        {
            return Result.Failure(new ApplicationError(
                "INVALID_RESET",
                "Informe email, token e nova senha.",
                ApplicationErrorType.Validation));
        }

        if (command.NewPassword.Trim().Length < 6)
        {
            return Result.Failure(new ApplicationError(
                "WEAK_PASSWORD",
                "A senha deve ter ao menos 6 caracteres.",
                ApplicationErrorType.Validation));
        }

        var email = LocalSignIn.NormalizeEmail(command.Email);
        var changed = await authenticationRepository.ConsumePasswordResetAsync(
            email,
            tokenHasher.Hash(command.Token.Trim()),
            passwordHasher.Hash(command.NewPassword.Trim(), email),
            cancellationToken);
        return changed
            ? Result.Success()
            : Result.Failure(new ApplicationError(
                "INVALID_RESET_TOKEN",
                "Link de recuperação inválido ou expirado.",
                ApplicationErrorType.Validation));
    }
}

public sealed class ListAccounts(IAuthenticationRepository authenticationRepository)
{
    public Task<IReadOnlyCollection<Account>> ExecuteAsync(CancellationToken cancellationToken = default)
        => authenticationRepository.ListAsync(cancellationToken);
}
