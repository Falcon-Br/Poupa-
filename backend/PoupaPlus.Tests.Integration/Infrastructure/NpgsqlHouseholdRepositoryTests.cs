using Npgsql;
using PoupaPlus.Domain.Households;
using PoupaPlus.Infrastructure.Persistence;
using PoupaPlus.Infrastructure.Persistence.Repositories;

namespace PoupaPlus.Tests.Integration.Infrastructure;

[Collection(PostgresCollection.Name)]
public sealed class NpgsqlHouseholdRepositoryTests(PostgresFixture database) : IAsyncLifetime
{
    private readonly Guid _ownerId = Guid.NewGuid();
    private readonly Guid _memberUserId = Guid.NewGuid();
    private readonly Guid _outsiderId = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await database.ResetAsync();
        await database.ExecuteAsync(
            """
            INSERT INTO users (id, name, email) VALUES
                (@ownerId, 'Owner', @ownerEmail),
                (@memberId, 'Registered Member', @memberEmail),
                (@outsiderId, 'Outsider', @outsiderEmail);
            """,
            new NpgsqlParameter("ownerId", _ownerId),
            new NpgsqlParameter("ownerEmail", $"{_ownerId:N}@example.test"),
            new NpgsqlParameter("memberId", _memberUserId),
            new NpgsqlParameter("memberEmail", $"{_memberUserId:N}@example.test"),
            new NpgsqlParameter("outsiderId", _outsiderId),
            new NpgsqlParameter("outsiderEmail", $"{_outsiderId:N}@example.test"));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Repository_PersistsHouseholdAndScopesMembershipReads()
    {
        var repository = CreateRepository();
        var household = await CreateHouseholdAsync(repository);
        var member = await repository.UpsertMemberAsync(
            _ownerId,
            NewRegisteredMember(household.Id, _memberUserId, HouseholdRole.Member));

        Assert.Equal(household, await repository.FindOwnedAsync(_ownerId));
        Assert.Equal(household, await repository.FindForMemberAsync(_memberUserId, household.Id));
        Assert.Null(await repository.FindForMemberAsync(_outsiderId, household.Id));
        Assert.Equal([member], await repository.ListMembersAsync(_ownerId, household.Id));
        Assert.Equal([member], await repository.ListMembersAsync(_memberUserId, household.Id));
        Assert.Empty(await repository.ListMembersAsync(_outsiderId, household.Id));
        Assert.Equal("Registered Member", member.Name);
    }

    [Fact]
    public async Task RegularMember_CannotInvitePromoteOrRemoveMembers()
    {
        var repository = CreateRepository();
        var household = await CreateHouseholdAsync(repository);
        var member = await repository.UpsertMemberAsync(
            _ownerId,
            NewRegisteredMember(household.Id, _memberUserId, HouseholdRole.Member));
        var invited = await repository.UpsertMemberAsync(
            _ownerId,
            NewInvitation(household.Id, "Invite", "invite@example.test"));

        Assert.False(await repository.CanManageMembersAsync(_memberUserId, household.Id));
        Assert.Null(await repository.FindMemberForManagementAsync(_memberUserId, household.Id, invited.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.UpsertMemberAsync(
            _memberUserId,
            member with { Role = HouseholdRole.Owner }));
        Assert.False(await repository.RemoveMemberAsync(_memberUserId, household.Id, invited.Id));

        var preserved = await repository.ListMembersAsync(_ownerId, household.Id);
        Assert.Equal(HouseholdRole.Member, preserved.Single(item => item.Id == member.Id).Role);
        Assert.Contains(preserved, item => item.Id == invited.Id);
    }

    [Fact]
    public async Task DelegatedOwner_CanInviteChangeRoleAndRemoveMembers()
    {
        var repository = CreateRepository();
        var household = await CreateHouseholdAsync(repository);
        await repository.UpsertMemberAsync(
            _ownerId,
            NewRegisteredMember(household.Id, _memberUserId, HouseholdRole.Owner));
        var invited = await repository.UpsertMemberAsync(
            _memberUserId,
            NewInvitation(household.Id, "Invite", "invite@example.test"));

        Assert.True(await repository.CanManageMembersAsync(_memberUserId, household.Id));
        var promoted = await repository.UpsertMemberAsync(
            _memberUserId,
            invited with { Role = HouseholdRole.Owner });
        Assert.Equal(HouseholdRole.Owner, promoted.Role);
        Assert.True(await repository.RemoveMemberAsync(_memberUserId, household.Id, invited.Id));
    }

    [Fact]
    public async Task CanonicalOwnerMember_CannotBeRemovedAtThePersistenceBoundary()
    {
        var repository = CreateRepository();
        var household = await CreateHouseholdAsync(repository);
        var ownerMember = await repository.UpsertMemberAsync(
            _ownerId,
            NewRegisteredMember(household.Id, _ownerId, HouseholdRole.Owner));

        Assert.False(await repository.RemoveMemberAsync(_ownerId, household.Id, ownerMember.Id));
        Assert.NotNull(await repository.FindMemberForManagementAsync(_ownerId, household.Id, ownerMember.Id));
    }

    private Task<Household> CreateHouseholdAsync(NpgsqlHouseholdRepository repository)
        => repository.UpsertAsync(
            _ownerId,
            new Household(Guid.NewGuid(), _ownerId, "Casa", DateTimeOffset.UtcNow));

    private static HouseholdMember NewRegisteredMember(
        Guid householdId,
        Guid userId,
        HouseholdRole role)
        => new(
            Guid.NewGuid(),
            householdId,
            userId,
            string.Empty,
            string.Empty,
            role,
            DateTimeOffset.UtcNow);

    private static HouseholdMember NewInvitation(Guid householdId, string name, string email)
        => new(
            Guid.NewGuid(),
            householdId,
            null,
            name,
            email,
            HouseholdRole.Member,
            DateTimeOffset.UtcNow);

    private NpgsqlHouseholdRepository CreateRepository()
        => new(new NpgsqlConnectionFactory(new DatabaseOptions
        {
            ConnectionString = database.ConnectionString,
            CommandTimeoutSeconds = 10
        }));
}
