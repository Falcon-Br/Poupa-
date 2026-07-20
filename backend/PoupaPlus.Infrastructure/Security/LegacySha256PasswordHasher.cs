using System.Security.Cryptography;
using System.Text;
using PoupaPlus.Application.Authentication;

namespace PoupaPlus.Infrastructure.Security;

public sealed class LegacySha256PasswordHasher : IPasswordHasher
{
    public string Hash(string password, string normalizedEmail)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{normalizedEmail}:{password}"));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public bool Verify(string password, string normalizedEmail, string passwordHash)
        => CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(Hash(password, normalizedEmail)),
            Encoding.ASCII.GetBytes(passwordHash));

    public bool NeedsRehash(string passwordHash) => true;
}
