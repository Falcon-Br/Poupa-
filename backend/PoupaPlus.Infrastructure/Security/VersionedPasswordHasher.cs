using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PoupaPlus.Application.Authentication;

namespace PoupaPlus.Infrastructure.Security;

public sealed class VersionedPasswordHasher : IPasswordHasher
{
    private const string Prefix = "poupa-pbkdf2-sha256";
    private const int FormatVersion = 1;
    private const int Iterations = 210_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public string Hash(string password, string normalizedEmail)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            HashSize);
        return string.Join(
            '$',
            Prefix,
            FormatVersion.ToString(CultureInfo.InvariantCulture),
            Iterations.ToString(CultureInfo.InvariantCulture),
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash));
    }

    public bool Verify(string password, string normalizedEmail, string passwordHash)
    {
        if (!passwordHash.StartsWith($"{Prefix}$", StringComparison.Ordinal))
        {
            return VerifyLegacy(password, normalizedEmail, passwordHash);
        }

        var parts = passwordHash.Split('$');
        if (parts.Length != 5 ||
            !int.TryParse(parts[1], CultureInfo.InvariantCulture, out var version) ||
            version != FormatVersion ||
            !int.TryParse(parts[2], CultureInfo.InvariantCulture, out var iterations) ||
            iterations is < 10_000 or > 1_000_000)
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[3]);
            var expected = Convert.FromBase64String(parts[4]);
            if (salt.Length < SaltSize || expected.Length != HashSize)
            {
                return false;
            }

            var actual = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public bool NeedsRehash(string passwordHash)
    {
        var parts = passwordHash.Split('$');
        return parts.Length != 5 ||
               !string.Equals(parts[0], Prefix, StringComparison.Ordinal) ||
               !int.TryParse(parts[1], CultureInfo.InvariantCulture, out var version) ||
               version != FormatVersion ||
               !int.TryParse(parts[2], CultureInfo.InvariantCulture, out var iterations) ||
               iterations < Iterations;
    }

    private static bool VerifyLegacy(string password, string normalizedEmail, string passwordHash)
    {
        var legacy = Convert.ToHexString(SHA256.HashData(
                Encoding.UTF8.GetBytes($"{normalizedEmail}:{password}")))
            .ToLowerInvariant();
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(legacy),
            Encoding.ASCII.GetBytes(passwordHash));
    }
}
