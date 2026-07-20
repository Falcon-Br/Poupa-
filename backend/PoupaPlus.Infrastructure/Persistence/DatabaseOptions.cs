namespace PoupaPlus.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public required string ConnectionString { get; init; }

    public int CommandTimeoutSeconds { get; init; } = 30;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            throw new InvalidOperationException("A database connection string is required.");
        }

        if (CommandTimeoutSeconds is < 1 or > 300)
        {
            throw new InvalidOperationException("Database command timeout must be between 1 and 300 seconds.");
        }
    }
}
