using Npgsql;
using PoupaPlus.Infrastructure.Persistence.Migrations;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class OwnershipIntegrityMigrationTests(PostgresFixture fixture) : IAsyncLifetime
{
    private readonly Guid firstUserId = Guid.NewGuid();
    private readonly Guid secondUserId = Guid.NewGuid();
    private readonly Guid firstCategoryId = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await fixture.ExecuteAsync(
            """
            INSERT INTO users (id, name, email)
            VALUES
                (@firstUserId, 'First owner', 'first-owner@example.test'),
                (@secondUserId, 'Second owner', 'second-owner@example.test');
            INSERT INTO categories (id, user_id, name, color)
            VALUES (@categoryId, @firstUserId, 'First category', '#176b5b');
            """,
            new NpgsqlParameter("firstUserId", firstUserId),
            new NpgsqlParameter("secondUserId", secondUserId),
            new NpgsqlParameter("categoryId", firstCategoryId));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Transaction_CannotReferenceAnotherUsersCategory()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => fixture.ExecuteAsync(
            """
            INSERT INTO transactions (id, user_id, kind, description, amount, category_id, occurred_at)
            VALUES (@id, @userId, 'variable_expense', 'Forged category', 10, @categoryId, DATE '2026-07-15');
            """,
            new NpgsqlParameter("id", Guid.NewGuid()),
            new NpgsqlParameter("userId", secondUserId),
            new NpgsqlParameter("categoryId", firstCategoryId)));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, error.SqlState);
        Assert.Equal(0, await fixture.ScalarAsync<int>("SELECT count(*) FROM transactions"));
    }

    [Fact]
    public async Task Budget_CannotReferenceAnotherUsersCategory()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => fixture.ExecuteAsync(
            """
            INSERT INTO budgets (
                id, user_id, category_id, name, color, budget_kind, monthly_amount,
                limit_amount, allocation_mode, allocation_value, preset, is_automatic)
            VALUES (
                @id, @userId, @categoryId, 'Forged budget', '#176b5b', 'expense', 100,
                100, 'fixed', 100, 'custom', true);
            """,
            new NpgsqlParameter("id", Guid.NewGuid()),
            new NpgsqlParameter("userId", secondUserId),
            new NpgsqlParameter("categoryId", firstCategoryId)));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, error.SqlState);
        Assert.Equal(0, await fixture.ScalarAsync<int>("SELECT count(*) FROM budgets"));
    }

    [Fact]
    public async Task NormalizedEmailAndHouseholdMembership_AreUnique()
    {
        var emailError = await Assert.ThrowsAsync<PostgresException>(() => fixture.ExecuteAsync(
            "INSERT INTO users (id, name, email) VALUES (@id, 'Duplicate', 'FIRST-OWNER@EXAMPLE.TEST')",
            new NpgsqlParameter("id", Guid.NewGuid())));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, emailError.SqlState);

        var householdId = Guid.NewGuid();
        await fixture.ExecuteAsync(
            """
            INSERT INTO households (id, owner_user_id, name) VALUES (@id, @ownerId, 'Household');
            INSERT INTO household_members (id, household_id, user_id, name, email, role)
            VALUES (@memberId, @id, @memberUserId, 'Second owner', 'second-owner@example.test', 'member');
            """,
            new NpgsqlParameter("id", householdId),
            new NpgsqlParameter("ownerId", firstUserId),
            new NpgsqlParameter("memberId", Guid.NewGuid()),
            new NpgsqlParameter("memberUserId", secondUserId));

        var memberError = await Assert.ThrowsAsync<PostgresException>(() => fixture.ExecuteAsync(
            """
            INSERT INTO household_members (id, household_id, user_id, name, email, role)
            VALUES (@id, @householdId, @userId, 'Duplicate member', 'SECOND-OWNER@example.test', 'member');
            """,
            new NpgsqlParameter("id", Guid.NewGuid()),
            new NpgsqlParameter("householdId", householdId),
            new NpgsqlParameter("userId", secondUserId)));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, memberError.SqlState);
    }

    [Theory]
    [InlineData("idx_household_members_user_household")]
    [InlineData("idx_transactions_category_owner")]
    [InlineData("idx_budgets_category_owner")]
    [InlineData("idx_predictable_incomes_user")]
    [InlineData("idx_sync_queue_user_item")]
    public async Task UserScopedIndexes_ArePresent(string indexName)
    {
        Assert.Equal(
            1,
            await fixture.ScalarAsync<int>(
                $"SELECT count(*) FROM pg_indexes WHERE schemaname = 'public' AND indexname = '{indexName}'"));
    }
}
