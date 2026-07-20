using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Households;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Households;
using PoupaPlus.Tests.TestDoubles;

namespace PoupaPlus.Tests.Application;

public sealed class HouseholdUseCaseTests
{
    [Fact]
    public async Task CreateHousehold_UsesAuthenticatedOwnerAndPersistsNormalizedInput()
    {
        var repository = new HouseholdRepositoryStub();
        var owner = Guid.NewGuid();
        var result = await new CreateHousehold(repository, new ClockStub(), new CurrentUserStub(owner)).ExecuteAsync(
            new CreateHouseholdCommand(null, "  Casa Silva  "));

        Assert.True(result.IsSuccess);
        Assert.Equal("Casa Silva", result.Value.Name);
        Assert.Equal(owner, result.Value.OwnerUserId);
        Assert.Equal(result.Value, repository.SavedHousehold);
    }

    [Fact]
    public async Task CreateMember_NormalizesInvitationWithoutAcceptingAClientUserId()
    {
        var repository = new HouseholdRepositoryStub { CanManageMembers = true };
        var owner = Guid.NewGuid();
        var result = await new CreateHouseholdMember(repository, new ClockStub(), new CurrentUserStub(owner)).ExecuteAsync(
            new CreateHouseholdMemberCommand(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "  Ana  ",
                "  ANA@EXAMPLE.COM ",
                "member"));

        Assert.True(result.IsSuccess);
        Assert.Equal("Ana", result.Value.Name);
        Assert.Equal("ana@example.com", result.Value.Email);
        Assert.Null(result.Value.UserId);
        Assert.Equal(HouseholdRole.Member, result.Value.Role);
        Assert.Equal(owner, repository.LastActorUserId);
    }

    [Fact]
    public async Task CreateMember_DeniesARegularMemberWithoutPersistingTheInvitation()
    {
        var repository = new HouseholdRepositoryStub { CanManageMembers = false };
        var result = await new CreateHouseholdMember(
                repository,
                new ClockStub(),
                new CurrentUserStub(Guid.NewGuid()))
            .ExecuteAsync(new CreateHouseholdMemberCommand(
                Guid.NewGuid(),
                null,
                "Ana",
                "ana@example.com",
                "owner"));

        Assert.True(result.IsFailure);
        Assert.Equal("HOUSEHOLD_MEMBER_NOT_FOUND", result.Error.Code);
        Assert.Null(repository.SavedMember);
    }

    [Fact]
    public async Task ChangeRole_AllowsAManagerToPromoteAMember()
    {
        var owner = Guid.NewGuid();
        var householdId = Guid.NewGuid();
        var member = new HouseholdMember(
            Guid.NewGuid(), householdId, Guid.NewGuid(), "Ana", "ana@example.com", HouseholdRole.Member, new ClockStub().UtcNow);
        var repository = new HouseholdRepositoryStub
        {
            MemberForManagement = member,
            HouseholdForMember = new Household(householdId, owner, "Casa", new ClockStub().UtcNow)
        };

        var result = await new ChangeHouseholdMemberRole(repository, new CurrentUserStub(owner)).ExecuteAsync(
            new ChangeHouseholdMemberRoleCommand(householdId, member.Id, "owner"));

        Assert.True(result.IsSuccess);
        Assert.Equal(HouseholdRole.Owner, result.Value.Role);
        Assert.Equal(HouseholdRole.Owner, repository.SavedMember!.Role);
    }

    [Fact]
    public async Task RemoveMember_RefusesToRemoveTheCanonicalOwner()
    {
        var owner = Guid.NewGuid();
        var householdId = Guid.NewGuid();
        var ownerMember = new HouseholdMember(
            Guid.NewGuid(), householdId, owner, "Owner", "owner@example.com", HouseholdRole.Owner, new ClockStub().UtcNow);
        var repository = new HouseholdRepositoryStub
        {
            MemberForManagement = ownerMember,
            HouseholdForMember = new Household(householdId, owner, "Casa", new ClockStub().UtcNow)
        };

        var result = await new RemoveHouseholdMember(repository, new CurrentUserStub(owner)).ExecuteAsync(
            new RemoveHouseholdMemberCommand(householdId, ownerMember.Id));

        Assert.True(result.IsFailure);
        Assert.Equal("HOUSEHOLD_OWNER_IMMUTABLE", result.Error.Code);
        Assert.False(repository.RemoveCalled);
    }

    private sealed class ClockStub : IClock
    {
        public DateTimeOffset UtcNow => new(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);
    }

    private sealed class HouseholdRepositoryStub : IHouseholdRepository
    {
        public Household? SavedHousehold { get; private set; }
        public HouseholdMember? SavedMember { get; private set; }
        public Guid? LastActorUserId { get; private set; }
        public bool CanManageMembers { get; init; }
        public HouseholdMember? MemberForManagement { get; init; }
        public Household? HouseholdForMember { get; init; }
        public bool RemoveCalled { get; private set; }

        public Task<Household?> FindOwnedAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult<Household?>(null);
        public Task<Household?> FindForMemberAsync(Guid userId, Guid householdId, CancellationToken cancellationToken = default)
            => Task.FromResult(HouseholdForMember);
        public Task<IReadOnlyCollection<HouseholdMember>> ListMembersAsync(Guid userId, Guid householdId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<HouseholdMember>>([]);
        public Task<bool> CanManageMembersAsync(Guid userId, Guid householdId, CancellationToken cancellationToken = default)
            => Task.FromResult(CanManageMembers);
        public Task<HouseholdMember?> FindMemberForManagementAsync(Guid userId, Guid householdId, Guid memberId, CancellationToken cancellationToken = default)
            => Task.FromResult(MemberForManagement);
        public Task<Household> UpsertAsync(Guid userId, Household household, CancellationToken cancellationToken = default)
        {
            LastActorUserId = userId;
            SavedHousehold = household;
            return Task.FromResult(household);
        }
        public Task<HouseholdMember> UpsertMemberAsync(Guid userId, HouseholdMember member, CancellationToken cancellationToken = default)
        {
            LastActorUserId = userId;
            SavedMember = member;
            return Task.FromResult(member);
        }
        public Task<bool> RemoveMemberAsync(Guid userId, Guid householdId, Guid memberId, CancellationToken cancellationToken = default)
        {
            RemoveCalled = true;
            return Task.FromResult(true);
        }
    }
}
