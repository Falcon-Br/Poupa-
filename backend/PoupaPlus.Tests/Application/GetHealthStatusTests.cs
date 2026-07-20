using PoupaPlus.Application.Health;

namespace PoupaPlus.Tests.Application;

public sealed class GetHealthStatusTests
{
    [Theory]
    [InlineData(true, "ok", "postgres-connected")]
    [InlineData(false, "degraded", "postgres-unavailable")]
    public async Task ExecuteAsync_MapsProbeStateWithoutHttpDependencies(
        bool isReady,
        string expectedStatus,
        string expectedDatabase)
    {
        var handler = new GetHealthStatus(new StubReadinessProbe(isReady));

        var result = await handler.ExecuteAsync();

        Assert.Equal("Poupa+ API", result.Service);
        Assert.Equal(expectedStatus, result.Status);
        Assert.Equal(expectedDatabase, result.Database);
    }

    private sealed class StubReadinessProbe(bool isReady) : IReadinessProbe
    {
        public Task<bool> IsReadyAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(isReady);
    }
}
