using System.Security.Cryptography;
using PoupaPlus.Application.Authentication;

namespace PoupaPlus.Infrastructure.Security;

public sealed class RecoveryTokenGenerator : IRecoveryTokenGenerator
{
    public string Generate() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
}
