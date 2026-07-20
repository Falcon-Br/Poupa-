using PoupaPlus.Infrastructure.Persistence;
using PoupaPlus.Infrastructure.Persistence.Migrations;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class SqlMigrationRunnerTests(PostgresFixture fixture)
{
    [Fact]
    public async Task BaselineMigration_IsRecordedAndIdempotent()
    {
        var runner = CreateRunner();
        var catalog = new EmbeddedMigrationCatalog();

        var rerun = await runner.ApplyAsync();

        Assert.NotNull(fixture.InitialMigrationResult);
        Assert.Equal(catalog.GetMigrations().Count, fixture.InitialMigrationResult.AppliedCount);
        Assert.Equal(0, rerun.AppliedCount);
        Assert.Equal(catalog.GetMigrations().Count, await fixture.ScalarAsync<int>("SELECT COUNT(*) FROM schema_migrations"));
        Assert.Equal(catalog.GetMigrations().Last().Version,
            await fixture.ScalarAsync<string>("SELECT max(version) FROM schema_migrations"));
    }

    [Fact]
    public async Task RuntimeValidator_AcceptsCurrentSchemaVersion()
    {
        var options = new DatabaseOptions
        {
            ConnectionString = fixture.ConnectionString,
            CommandTimeoutSeconds = 30
        };
        var validator = new RequiredSchemaVersionValidator(
            new NpgsqlConnectionFactory(options),
            new EmbeddedMigrationCatalog());

        await validator.ValidateAsync();
    }

    private SqlMigrationRunner CreateRunner() => new(
        new MigrationDatabaseOptions
        {
            ConnectionString = fixture.ConnectionString,
            CommandTimeoutSeconds = 30
        },
        new EmbeddedMigrationCatalog());
}
