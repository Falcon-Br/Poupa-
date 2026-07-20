using System.Security.Cryptography;
using System.Text;
using PoupaPlus.Infrastructure.Security;

namespace PoupaPlus.Tests.Infrastructure;

public sealed class VersionedPasswordHasherTests
{
    [Fact]
    public void CurrentHash_IsSaltedVersionedAndVerifiable()
    {
        var hasher = new VersionedPasswordHasher();

        var first = hasher.Hash("correct horse battery staple", "ana@example.com");
        var second = hasher.Hash("correct horse battery staple", "ana@example.com");

        Assert.StartsWith("poupa-pbkdf2-sha256$1$", first);
        Assert.NotEqual(first, second);
        Assert.True(hasher.Verify("correct horse battery staple", "ana@example.com", first));
        Assert.False(hasher.Verify("wrong", "ana@example.com", first));
        Assert.False(hasher.NeedsRehash(first));
    }

    [Fact]
    public void LegacySha256_IsAcceptedOnlyForTransparentUpgrade()
    {
        const string email = "ana@example.com";
        const string password = "legacy-password";
        var legacy = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{email}:{password}")))
            .ToLowerInvariant();
        var hasher = new VersionedPasswordHasher();

        Assert.True(hasher.Verify(password, email, legacy));
        Assert.True(hasher.NeedsRehash(legacy));
        Assert.False(hasher.Verify("wrong", email, legacy));
    }
}
