namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class SyncMetadataMigrationTests(PostgresFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData("transactions", "details")]
    [InlineData("transactions", "version")]
    [InlineData("transactions", "updated_at")]
    [InlineData("transactions", "deleted_at")]
    [InlineData("categories", "version")]
    [InlineData("goals", "version")]
    [InlineData("budgets", "version")]
    [InlineData("predictable_incomes", "version")]
    [InlineData("sync_queue", "base_version")]
    [InlineData("sync_queue", "result_version")]
    [InlineData("sync_queue", "payload_hash")]
    public async Task CurrentSchema_ContainsRequiredMetadata(string table, string column)
    {
        var count = await fixture.ScalarAsync<int>(
            $"SELECT count(*) FROM information_schema.columns WHERE table_schema = 'public' AND table_name = '{table}' AND column_name = '{column}'");

        Assert.Equal(1, count);
    }

    [Fact]
    public async Task CurrentSchema_ContainsCursorOrderedChangeLog()
    {
        Assert.Equal(
            1,
            await fixture.ScalarAsync<int>(
                "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'sync_changes'"));
    }
}
