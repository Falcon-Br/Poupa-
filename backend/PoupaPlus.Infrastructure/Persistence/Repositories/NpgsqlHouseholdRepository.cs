using Npgsql;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Domain.Households;

namespace PoupaPlus.Infrastructure.Persistence.Repositories;

public sealed class NpgsqlHouseholdRepository(INpgsqlConnectionFactory connectionFactory) : IHouseholdRepository
{
    public async Task<Household?> FindOwnedAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            "SELECT id, owner_user_id, name, created_at FROM households WHERE owner_user_id = @userId ORDER BY created_at LIMIT 1",
            connection);
        command.Parameters.AddWithValue("userId", userId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadHousehold(reader) : null;
    }

    public async Task<Household?> FindForMemberAsync(
        Guid userId,
        Guid householdId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            SELECT h.id, h.owner_user_id, h.name, h.created_at
            FROM households h
            WHERE h.id = @householdId
              AND (h.owner_user_id = @userId OR EXISTS (
                  SELECT 1 FROM household_members hm
                  WHERE hm.household_id = h.id AND hm.user_id = @userId));
            """,
            connection);
        command.Parameters.AddWithValue("householdId", householdId);
        command.Parameters.AddWithValue("userId", userId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadHousehold(reader) : null;
    }

    public async Task<IReadOnlyCollection<HouseholdMember>> ListMembersAsync(
        Guid userId,
        Guid householdId,
        CancellationToken cancellationToken = default)
    {
        var members = new List<HouseholdMember>();
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            SELECT hm.id, hm.household_id, hm.user_id, hm.name, hm.email, hm.role, hm.created_at
            FROM household_members hm
            INNER JOIN households h ON h.id = hm.household_id
            WHERE hm.household_id = @householdId
              AND (h.owner_user_id = @userId OR EXISTS (
                  SELECT 1 FROM household_members actor
                  WHERE actor.household_id = h.id AND actor.user_id = @userId))
            ORDER BY hm.created_at, hm.id;
            """,
            connection);
        command.Parameters.AddWithValue("householdId", householdId);
        command.Parameters.AddWithValue("userId", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            members.Add(ReadMember(reader));
        }

        return members;
    }

    public async Task<bool> CanManageMembersAsync(
        Guid userId,
        Guid householdId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        return await CanManageMembersAsync(userId, householdId, connection, cancellationToken);
    }

    public async Task<HouseholdMember?> FindMemberForManagementAsync(
        Guid userId,
        Guid householdId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            SELECT hm.id, hm.household_id, hm.user_id, hm.name, hm.email, hm.role, hm.created_at
            FROM household_members hm
            INNER JOIN households h ON h.id = hm.household_id
            WHERE hm.id = @memberId
              AND hm.household_id = @householdId
              AND (h.owner_user_id = @userId OR EXISTS (
                  SELECT 1 FROM household_members actor
                  WHERE actor.household_id = h.id
                    AND actor.user_id = @userId
                    AND actor.role = 'owner'));
            """,
            connection);
        command.Parameters.AddWithValue("memberId", memberId);
        command.Parameters.AddWithValue("householdId", householdId);
        command.Parameters.AddWithValue("userId", userId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadMember(reader) : null;
    }

    public async Task<Household> UpsertAsync(
        Guid userId,
        Household household,
        CancellationToken cancellationToken = default)
    {
        if (household.OwnerUserId != userId)
        {
            throw new InvalidOperationException("Household ownership does not match the repository scope.");
        }

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            INSERT INTO households (id, owner_user_id, name)
            VALUES (@id, @ownerUserId, @name)
            ON CONFLICT (id) DO UPDATE SET name = EXCLUDED.name
            WHERE households.owner_user_id = @ownerUserId
            RETURNING id, owner_user_id, name, created_at;
            """,
            connection);
        command.Parameters.AddWithValue("id", household.Id);
        command.Parameters.AddWithValue("ownerUserId", userId);
        command.Parameters.AddWithValue("name", household.Name);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("The household could not be persisted in the requested owner scope.");
        }

        return ReadHousehold(reader);
    }

    public async Task<HouseholdMember> UpsertMemberAsync(
        Guid userId,
        HouseholdMember member,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        if (!await CanManageMembersAsync(userId, member.HouseholdId, connection, cancellationToken))
        {
            throw new InvalidOperationException("The household member could not be persisted in the requested scope.");
        }

        var (name, email) = await ResolveMemberIdentityAsync(member, connection, cancellationToken);
        await using var command = CreateCommand(
            """
            INSERT INTO household_members (id, household_id, user_id, name, email, role)
            SELECT @id, h.id, @memberUserId, @name, @email, @role
            FROM households h
            WHERE h.id = @householdId
              AND (h.owner_user_id = @actorUserId OR EXISTS (
                  SELECT 1 FROM household_members actor
                  WHERE actor.household_id = h.id
                    AND actor.user_id = @actorUserId
                    AND actor.role = 'owner'))
            ON CONFLICT (id) DO UPDATE
            SET user_id = EXCLUDED.user_id,
                name = EXCLUDED.name,
                email = EXCLUDED.email,
                role = EXCLUDED.role
            WHERE household_members.household_id = @householdId
            RETURNING id, household_id, user_id, name, email, role, created_at;
            """,
            connection);
        command.Parameters.AddWithValue("id", member.Id);
        command.Parameters.AddWithValue("householdId", member.HouseholdId);
        command.Parameters.AddWithValue("actorUserId", userId);
        command.Parameters.AddWithValue("memberUserId", (object?)member.UserId ?? DBNull.Value);
        command.Parameters.AddWithValue("name", name);
        command.Parameters.AddWithValue("email", email);
        command.Parameters.AddWithValue("role", member.Role == HouseholdRole.Owner ? "owner" : "member");
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("The household member could not be persisted in the requested scope.");
        }

        return ReadMember(reader);
    }

    public async Task<bool> RemoveMemberAsync(
        Guid userId,
        Guid householdId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(
            """
            DELETE FROM household_members hm
            USING households h
            WHERE hm.id = @memberId
              AND hm.household_id = @householdId
              AND h.id = hm.household_id
              AND hm.user_id IS DISTINCT FROM h.owner_user_id
              AND (h.owner_user_id = @userId OR EXISTS (
                  SELECT 1 FROM household_members actor
                  WHERE actor.household_id = h.id
                    AND actor.user_id = @userId
                    AND actor.role = 'owner'));
            """,
            connection);
        command.Parameters.AddWithValue("memberId", memberId);
        command.Parameters.AddWithValue("householdId", householdId);
        command.Parameters.AddWithValue("userId", userId);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private async Task<(string Name, string Email)> ResolveMemberIdentityAsync(
        HouseholdMember member,
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        if (!member.UserId.HasValue)
        {
            return (member.Name, member.Email);
        }

        await using var command = CreateCommand(
            "SELECT name, email FROM users WHERE id = @userId LIMIT 1",
            connection);
        command.Parameters.AddWithValue("userId", member.UserId.Value);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("Registered user was not found.");
        }

        return (reader.GetString(0), reader.GetString(1));
    }

    private async Task<bool> CanManageMembersAsync(
        Guid userId,
        Guid householdId,
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        await using var command = CreateCommand(
            """
            SELECT EXISTS (
                SELECT 1 FROM households h
                WHERE h.id = @householdId
                  AND (h.owner_user_id = @userId OR EXISTS (
                      SELECT 1 FROM household_members actor
                      WHERE actor.household_id = h.id
                        AND actor.user_id = @userId
                        AND actor.role = 'owner')));
            """,
            connection);
        command.Parameters.AddWithValue("householdId", householdId);
        command.Parameters.AddWithValue("userId", userId);
        return Convert.ToBoolean(await command.ExecuteScalarAsync(cancellationToken));
    }

    private NpgsqlCommand CreateCommand(string sql, NpgsqlConnection connection)
        => new(sql, connection) { CommandTimeout = connectionFactory.CommandTimeoutSeconds };

    private static Household ReadHousehold(NpgsqlDataReader reader) => new(
        reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2), reader.GetFieldValue<DateTimeOffset>(3));

    private static HouseholdMember ReadMember(NpgsqlDataReader reader) => new(
        reader.GetGuid(0),
        reader.GetGuid(1),
        reader.IsDBNull(2) ? null : reader.GetGuid(2),
        reader.GetString(3),
        reader.GetString(4),
        reader.GetString(5) == "owner" ? HouseholdRole.Owner : HouseholdRole.Member,
        reader.GetFieldValue<DateTimeOffset>(6));
}
