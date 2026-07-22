using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PoupaPlus.Tests.Integration.Infrastructure;

namespace PoupaPlus.Tests.Integration.E2E;

[Collection(PostgresCollection.Name)]
public sealed class FinancialTransactionRoundTripE2ETests(PostgresFixture database) : IAsyncLifetime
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
    public async Task Transactions_PreserveFourKindsDetailsAndIncomeCategoriesAcrossCreateUpdateReadImportAndSync()
    {
        await database.ResetAsync();
        var userId = Guid.NewGuid();
        var session = await SecurityE2EClient.RegisterAsync(
            _client,
            userId,
            "financial-round-trip@example.test");
        var incomeCategoryId = Guid.NewGuid();
        using (var categoryRequest = session.CreateRequest(
            HttpMethod.Post,
            "/api/v1/categories",
            JsonContent.Create(new
            {
                id = incomeCategoryId,
                name = "Receitas",
                color = "#176b5b",
                householdId = (Guid?)null
            }),
            includeAntiforgery: true))
        using (var categoryResponse = await _client.SendAsync(categoryRequest))
        {
            Assert.Equal(HttpStatusCode.Created, categoryResponse.StatusCode);
        }

        var expected = new Dictionary<Guid, (string Kind, string Details)>();
        var incomeIds = new List<Guid>();
        var fixedIncomeId = Guid.Empty;
        var kinds = new[]
        {
            "FixedIncome",
            "VariableIncome",
            "FixedExpense",
            "VariableExpense"
        };

        foreach (var kind in kinds)
        {
            var id = Guid.NewGuid();
            var details = "Details for " + kind;
            var isIncome = kind.EndsWith("Income", StringComparison.Ordinal);
            expected[id] = (kind, details);
            if (isIncome)
            {
                incomeIds.Add(id);
            }

            if (kind == "FixedIncome")
            {
                fixedIncomeId = id;
            }
            using var request = session.CreateRequest(
                HttpMethod.Post,
                "/api/v1/transactions",
                JsonContent.Create(new
                {
                    id,
                    kind,
                    description = "Entry " + kind,
                    details,
                    amount = 125.50m,
                    categoryId = isIncome ? incomeCategoryId : (Guid?)null,
                    occurredAt = "2026-07-22"
                }),
                includeAntiforgery: true);
            using var response = await _client.SendAsync(request);

            Assert.True(
                response.StatusCode == HttpStatusCode.Created,
                await response.Content.ReadAsStringAsync());
        }

        var updatedId = fixedIncomeId;
        expected[updatedId] = ("FixedIncome", "Updated through sync");
        using (var syncRequest = session.CreateRequest(
            HttpMethod.Post,
            "/api/v1/sync/push",
            JsonContent.Create(new
            {
                items = new[]
                {
                    new
                    {
                        queueItemId = Guid.NewGuid(),
                        entity = "transaction",
                        entityId = updatedId,
                        operation = "update",
                        payload = new
                        {
                            id = updatedId,
                            kind = "FixedIncome",
                            description = "Updated entry",
                            details = "Updated through sync",
                            amount = 250m,
                            categoryId = incomeCategoryId,
                            occurredAt = "2026-07-23"
                        }
                    }
                }
            }),
            includeAntiforgery: true))
        using (var syncResponse = await _client.SendAsync(syncRequest))
        {
            Assert.Equal(HttpStatusCode.OK, syncResponse.StatusCode);
            using var syncDocument = JsonDocument.Parse(await syncResponse.Content.ReadAsStringAsync());
            Assert.Equal("synced", syncDocument.RootElement.GetProperty("results")[0].GetProperty("status").GetString());
        }

        var importedId = Guid.NewGuid();
        expected[importedId] = ("VariableExpense", "Imported details");
        using (var importRequest = session.CreateRequest(
            HttpMethod.Post,
            "/api/v1/imports/statement",
            JsonContent.Create(new
            {
                transactions = new[]
                {
                    new
                    {
                        id = importedId,
                        kind = "VariableExpense",
                        description = "Imported entry",
                        details = "Imported details",
                        amount = 75m,
                        categoryId = (Guid?)null,
                        occurredAt = "2026-07-24"
                    }
                }
            }),
            includeAntiforgery: true))
        using (var importResponse = await _client.SendAsync(importRequest))
        {
            Assert.Equal(HttpStatusCode.OK, importResponse.StatusCode);
        }

        using var listRequest = session.CreateRequest(
            HttpMethod.Get,
            "/api/v1/transactions?page=1&pageSize=100");
        using var listResponse = await _client.SendAsync(listRequest);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        using var document = JsonDocument.Parse(await listResponse.Content.ReadAsStringAsync());
        var items = document.RootElement.GetProperty("items").EnumerateArray().ToDictionary(
            item => item.GetProperty("id").GetGuid());

        Assert.Equal(expected.Count, items.Count);
        foreach (var (id, contract) in expected)
        {
            Assert.Equal(contract.Kind, items[id].GetProperty("kind").GetString());
            Assert.Equal(contract.Details, items[id].GetProperty("details").GetString());
        }

        Assert.All(
            incomeIds,
            id => Assert.Equal(incomeCategoryId, items[id].GetProperty("categoryId").GetGuid()));
    }
}