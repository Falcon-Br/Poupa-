using System.Security.Cryptography;
using System.Text;
using PoupaPlus.Application.Authentication;

namespace PoupaPlus.Infrastructure.Security;

public sealed class RecoveryTokenHasher : IRecoveryTokenHasher
{
    public string Hash(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}
