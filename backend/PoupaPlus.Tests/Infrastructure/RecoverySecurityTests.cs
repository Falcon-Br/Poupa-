using System.Text.RegularExpressions;
using PoupaPlus.Infrastructure.Security;

namespace PoupaPlus.Tests.Infrastructure;

public sealed partial class RecoverySecurityTests
{
    [Fact]
    public void GeneratorCreatesIndependentCryptographicallySizedTokens()
    {
        var generator = new RecoveryTokenGenerator();

        var first = generator.Generate();
        var second = generator.Generate();

        Assert.NotEqual(first, second);
        Assert.Matches(HexTokenPattern(), first);
        Assert.Matches(HexTokenPattern(), second);
    }

    [Fact]
    public void HasherIsDeterministicWithoutPersistingTheRawToken()
    {
        var hasher = new RecoveryTokenHasher();
        const string token = "public-recovery-token";

        var first = hasher.Hash(token);

        Assert.Equal(first, hasher.Hash(token));
        Assert.NotEqual(token, first);
        Assert.Matches(HexTokenPattern(), first);
    }

    [GeneratedRegex("^[a-f0-9]{64}$", RegexOptions.CultureInvariant)]
    private static partial Regex HexTokenPattern();
}
