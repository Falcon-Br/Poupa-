using System.Net;
using System.Net.Http.Json;
using Npgsql;
using PoupaPlus.Infrastructure.Security;
using PoupaPlus.Tests.Integration.Infrastructure;

namespace PoupaPlus.Tests.Integration.E2E;

[Collection(PostgresCollection.Name)]
public sealed class SecurityNegativeE2ETests(PostgresFixture database) : IAsyncLifetime
{
    private ApiProcess _api = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _api = await ApiProcess.StartAsync(database);
        _client = _api.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _api.DisposeAsync();
    }

    [Fact]
    public async Task ProtectedEndpoint_RejectsMissingAndInvalidSessionsWithSameSanitizedProblem()
    {
        await database.ResetAsync();

        using var missingResponse = await _client.GetAsync("/api/v1/transactions");
        using var invalidRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/transactions");
        invalidRequest.Headers.TryAddWithoutValidation(
            "Cookie",
            "__Host-PoupaPlus.Session=invalid-session");
        using var invalidResponse = await _client.SendAsync(invalidRequest);

        Assert.Equal(HttpStatusCode.Unauthorized, missingResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, invalidResponse.StatusCode);
        var missingBody = await missingResponse.Content.ReadAsStringAsync();
        var invalidBody = await invalidResponse.Content.ReadAsStringAsync();
        Assert.Equal(missingBody, invalidBody);
        Assert.Contains("AUTHENTICATION_REQUIRED", missingBody);
        Assert.DoesNotContain("Npgsql", missingBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("stack", missingBody, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task InvalidLogin_DoesNotEnumerateRegisteredEmail()
    {
        await database.ResetAsync();
        const string registeredEmail = "registered-login@example.test";
        await SecurityE2EClient.RegisterAsync(
            _client,
            Guid.NewGuid(),
            registeredEmail);

        using var existingResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = registeredEmail, password = "wrong-password" });
        using var unknownResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = "unknown-login@example.test", password = "wrong-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, existingResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownResponse.StatusCode);
        var existingBody = await existingResponse.Content.ReadAsStringAsync();
        var unknownBody = await unknownResponse.Content.ReadAsStringAsync();
        Assert.Equal(existingBody, unknownBody);
        Assert.Contains("INVALID_CREDENTIALS", existingBody);
        Assert.DoesNotContain(registeredEmail, existingBody, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RetiredDirectoryAndLocalIdentityRoutes_AreUnavailable()
    {
        await database.ResetAsync();
        const string registeredEmail = "private-account@example.test";
        await SecurityE2EClient.RegisterAsync(
            _client,
            Guid.NewGuid(),
            registeredEmail);

        using var directoryResponse = await _client.GetAsync("/api/users");
        using var identityResponse = await _client.PostAsJsonAsync(
            "/api/auth/local",
            new { id = Guid.NewGuid(), email = registeredEmail });

        Assert.Equal(HttpStatusCode.NotFound, directoryResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, identityResponse.StatusCode);
        Assert.DoesNotContain(
            registeredEmail,
            await directoryResponse.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            registeredEmail,
            await identityResponse.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PasswordResetRequest_HasTheSameObservableContractForExistingAndUnknownAccounts()
    {
        await database.ResetAsync();
        const string registeredEmail = "reset-parity@example.test";
        await SecurityE2EClient.RegisterAsync(
            _client,
            Guid.NewGuid(),
            registeredEmail);

        using var existingResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/password-reset",
            new { email = registeredEmail });
        using var unknownResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/password-reset",
            new { email = "unknown-reset@example.test" });

        Assert.Equal(HttpStatusCode.OK, existingResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, unknownResponse.StatusCode);
        Assert.Equal(
            existingResponse.Content.Headers.ContentType?.MediaType,
            unknownResponse.Content.Headers.ContentType?.MediaType);
        Assert.Equal(
            await existingResponse.Content.ReadAsStringAsync(),
            await unknownResponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PasswordResetToken_IsSingleUse_RejectsExpiry_AndRevokesTheExistingSession()
    {
        await database.ResetAsync();
        var userId = Guid.NewGuid();
        const string email = "reset-token@example.test";
        var session = await SecurityE2EClient.RegisterAsync(_client, userId, email);
        const string token = "single-use-token";
        await SeedResetTokenAsync(userId, token, DateTimeOffset.UtcNow.AddMinutes(10));

        var confirmBody = new
        {
            email,
            token,
            newPassword = "new-correct-password"
        };
        using var firstResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/password-reset/confirm",
            confirmBody);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        using var oldSessionRequest = session.CreateRequest(
            HttpMethod.Get,
            "/api/v1/account/me");
        using var oldSessionResponse = await _client.SendAsync(oldSessionRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, oldSessionResponse.StatusCode);

        using var reusedResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/password-reset/confirm",
            confirmBody);
        Assert.Equal(HttpStatusCode.BadRequest, reusedResponse.StatusCode);
        Assert.Equal(
            "INVALID_RESET_TOKEN",
            await SecurityE2EClient.ReadProblemCodeAsync(reusedResponse));

        const string expiredToken = "expired-token";
        await SeedResetTokenAsync(userId, expiredToken, DateTimeOffset.UtcNow.AddMinutes(-1));
        using var expiredResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/password-reset/confirm",
            new
            {
                email,
                token = expiredToken,
                newPassword = "another-password"
            });
        Assert.Equal(HttpStatusCode.BadRequest, expiredResponse.StatusCode);
        Assert.Equal(
            "INVALID_RESET_TOKEN",
            await SecurityE2EClient.ReadProblemCodeAsync(expiredResponse));

        using var newPasswordLogin = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email, password = "new-correct-password" });
        Assert.Equal(HttpStatusCode.OK, newPasswordLogin.StatusCode);
    }

    [Fact]
    public async Task AuthenticatedMutationWithoutAntiforgery_DoesNotChangeState()
    {
        await database.ResetAsync();
        var userId = Guid.NewGuid();
        var session = await SecurityE2EClient.RegisterAsync(
            _client,
            userId,
            "csrf-user@example.test");
        using var request = session.CreateRequest(
            HttpMethod.Post,
            "/api/v1/transactions",
            JsonContent.Create(new
            {
                id = Guid.NewGuid(),
                kind = "VariableExpense",
                description = "Must not be saved",
                amount = 42.50m,
                categoryId = (Guid?)null,
                occurredAt = "2026-07-22"
            }));
        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "ANTIFORGERY_VALIDATION_FAILED",
            await SecurityE2EClient.ReadProblemCodeAsync(response));
        Assert.Equal(
            0L,
            await database.ScalarAsync<long>(
                "SELECT count(*) FROM transactions WHERE user_id = @userId",
                new NpgsqlParameter("userId", userId)));
    }

    [Fact]
    public async Task ForeignAndMissingTransactionIdentifiers_HaveTheSameDeleteContract()
    {
        await database.ResetAsync();
        var ownerId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        await SecurityE2EClient.RegisterAsync(
            _client,
            ownerId,
            "transaction-owner@example.test");
        var actor = await SecurityE2EClient.RegisterAsync(
            _client,
            actorId,
            "transaction-actor@example.test");
        var foreignTransactionId = Guid.NewGuid();
        await database.ExecuteAsync(
            """
            INSERT INTO transactions
                (id, user_id, kind, description, amount, occurred_at)
            VALUES
                (@id, @userId, 'variable_expense', 'Private transaction', 100, DATE '2026-07-22');
            """,
            new NpgsqlParameter("id", foreignTransactionId),
            new NpgsqlParameter("userId", ownerId));

        using var foreignRequest = actor.CreateRequest(
            HttpMethod.Delete,
            "/api/v1/transactions",
            JsonContent.Create(new { transactionIds = new[] { foreignTransactionId } }),
            includeAntiforgery: true);
        using var foreignResponse = await _client.SendAsync(foreignRequest);
        using var missingRequest = actor.CreateRequest(
            HttpMethod.Delete,
            "/api/v1/transactions",
            JsonContent.Create(new { transactionIds = new[] { Guid.NewGuid() } }),
            includeAntiforgery: true);
        using var missingResponse = await _client.SendAsync(missingRequest);

        Assert.Equal(HttpStatusCode.OK, foreignResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, missingResponse.StatusCode);
        Assert.Equal(
            await foreignResponse.Content.ReadAsStringAsync(),
            await missingResponse.Content.ReadAsStringAsync());
        Assert.Equal(
            1L,
            await database.ScalarAsync<long>(
                "SELECT count(*) FROM transactions WHERE id = @id AND user_id = @userId",
                new NpgsqlParameter("id", foreignTransactionId),
                new NpgsqlParameter("userId", ownerId)));
    }

    [Fact]
    public async Task HouseholdMemberCannotEscalate_AndOutsiderCannotEnumerateMembership()
    {
        await database.ResetAsync();
        var ownerId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var outsiderId = Guid.NewGuid();
        await SecurityE2EClient.RegisterAsync(
            _client,
            ownerId,
            "household-owner@example.test");
        var member = await SecurityE2EClient.RegisterAsync(
            _client,
            memberId,
            "household-member@example.test");
        var outsider = await SecurityE2EClient.RegisterAsync(
            _client,
            outsiderId,
            "household-outsider@example.test");
        var householdId = Guid.NewGuid();
        var memberRecordId = Guid.NewGuid();
        var targetMemberId = Guid.NewGuid();
        await database.ExecuteAsync(
            """
            INSERT INTO households (id, owner_user_id, name)
            VALUES (@householdId, @ownerId, 'Private household');

            INSERT INTO household_members
                (id, household_id, user_id, name, email, role)
            VALUES
                (@memberRecordId, @householdId, @memberId, 'Member', 'member@example.test', 'member'),
                (@targetMemberId, @householdId, NULL, 'Invite', 'invite@example.test', 'member');
            """,
            new NpgsqlParameter("householdId", householdId),
            new NpgsqlParameter("ownerId", ownerId),
            new NpgsqlParameter("memberRecordId", memberRecordId),
            new NpgsqlParameter("memberId", memberId),
            new NpgsqlParameter("targetMemberId", targetMemberId));

        using var escalationRequest = member.CreateRequest(
            HttpMethod.Patch,
            "/api/v1/households/" + householdId + "/members/" + targetMemberId + "/role",
            JsonContent.Create(new { role = "owner" }),
            includeAntiforgery: true);
        using var escalationResponse = await _client.SendAsync(escalationRequest);

        Assert.Equal(HttpStatusCode.NotFound, escalationResponse.StatusCode);
        Assert.Equal(
            "HOUSEHOLD_MEMBER_NOT_FOUND",
            await SecurityE2EClient.ReadProblemCodeAsync(escalationResponse));
        Assert.Equal(
            "member",
            await database.ScalarAsync<string>(
                "SELECT role FROM household_members WHERE id = @id",
                new NpgsqlParameter("id", targetMemberId)));

        using var foreignRequest = outsider.CreateRequest(
            HttpMethod.Get,
            "/api/v1/households/" + householdId + "/members");
        using var foreignResponse = await _client.SendAsync(foreignRequest);
        using var missingRequest = outsider.CreateRequest(
            HttpMethod.Get,
            "/api/v1/households/" + Guid.NewGuid() + "/members");
        using var missingResponse = await _client.SendAsync(missingRequest);

        Assert.Equal(HttpStatusCode.OK, foreignResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, missingResponse.StatusCode);
        Assert.Equal(
            await foreignResponse.Content.ReadAsStringAsync(),
            await missingResponse.Content.ReadAsStringAsync());
        Assert.Equal("[]", await foreignResponse.Content.ReadAsStringAsync());
    }

    private Task SeedResetTokenAsync(
        Guid userId,
        string token,
        DateTimeOffset expiresAt)
        => database.ExecuteAsync(
            """
            INSERT INTO password_reset_tokens (id, user_id, token_hash, expires_at)
            VALUES (@id, @userId, @tokenHash, @expiresAt);
            """,
            new NpgsqlParameter("id", Guid.NewGuid()),
            new NpgsqlParameter("userId", userId),
            new NpgsqlParameter("tokenHash", new RecoveryTokenHasher().Hash(token)),
            new NpgsqlParameter("expiresAt", expiresAt));
}

[Collection(PostgresCollection.Name)]
public sealed class LoginRateLimitE2ETests(PostgresFixture database) : IAsyncLifetime
{
    private ApiProcess _api = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _api = await ApiProcess.StartAsync(database, loginPermitLimit: 2);
        _client = _api.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _api.DisposeAsync();
    }

    [Fact]
    public async Task LoginLimit_Returns429WithRetryAfter_BeforeEvaluatingValidCredentials()
    {
        await database.ResetAsync();
        const string email = "rate-limit@example.test";
        await SecurityE2EClient.RegisterAsync(_client, Guid.NewGuid(), email);

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var rejectedCredentials = await _client.PostAsJsonAsync(
                "/api/v1/auth/login",
                new { email, password = "wrong-password" });
            Assert.Equal(HttpStatusCode.Unauthorized, rejectedCredentials.StatusCode);
        }

        using var limitedResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email, password = "correct-horse" });

        Assert.Equal(HttpStatusCode.TooManyRequests, limitedResponse.StatusCode);
        Assert.True(limitedResponse.Headers.RetryAfter is not null);
        Assert.Equal(
            "RATE_LIMIT_EXCEEDED",
            await SecurityE2EClient.ReadProblemCodeAsync(limitedResponse));
        Assert.False(limitedResponse.Headers.Contains("Set-Cookie"));
    }
}
