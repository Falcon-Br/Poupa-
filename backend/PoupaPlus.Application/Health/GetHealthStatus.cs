namespace PoupaPlus.Application.Health;

public interface IReadinessProbe
{
    Task<bool> IsReadyAsync(CancellationToken cancellationToken = default);
}

public sealed record HealthStatus(string Service, string Status, string Database);

public sealed class GetHealthStatus(IReadinessProbe readinessProbe)
{
    public async Task<HealthStatus> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var databaseReady = await readinessProbe.IsReadyAsync(cancellationToken);

        return new HealthStatus(
            "Poupa+ API",
            databaseReady ? "ok" : "degraded",
            databaseReady ? "postgres-connected" : "postgres-unavailable");
    }
}
