using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;
using PoupaPlus.Api.Authentication;
using PoupaPlus.Api.Middleware;
using PoupaPlus.Api.Security;
using PoupaPlus.Application.Abstractions;
using PoupaPlus.Application.Authentication;
using PoupaPlus.Application.Budgets;
using PoupaPlus.Application.Categories;
using PoupaPlus.Application.Common;
using PoupaPlus.Application.Finance;
using PoupaPlus.Application.Goals;
using PoupaPlus.Application.Health;
using PoupaPlus.Application.Households;
using PoupaPlus.Application.Persistence;
using PoupaPlus.Application.PredictableIncomes;
using PoupaPlus.Application.Sync;
using PoupaPlus.Application.Transactions;
using PoupaPlus.Domain.Finance;
using PoupaPlus.Infrastructure.Health;
using PoupaPlus.Infrastructure.Persistence;
using PoupaPlus.Infrastructure.Persistence.Migrations;
using PoupaPlus.Infrastructure.Persistence.Queries;
using PoupaPlus.Infrastructure.Persistence.Repositories;
using PoupaPlus.Infrastructure.Security;
using PoupaPlus.Infrastructure.Time;

var builder = WebApplication.CreateBuilder(args);
var isMigrationCommand = args.Any(argument => string.Equals(argument, "migrate", StringComparison.OrdinalIgnoreCase));

var configuredUrls = builder.Configuration["ASPNETCORE_URLS"] ?? builder.Configuration["urls"];
if (string.IsNullOrWhiteSpace(configuredUrls))
{
    builder.WebHost.UseUrls("http://localhost:5254", "http://127.0.0.1:5254");
}

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddPoupaPlusRequestSecurity(builder.Configuration, builder.Environment);

var accountSessionOptions = new AccountSessionOptions
{
    Lifetime = TimeSpan.FromHours(builder.Configuration.GetValue<double?>("Authentication:SessionLifetimeHours") ?? 8)
};
accountSessionOptions.Validate();
builder.Services.AddSingleton(accountSessionOptions);
builder.Services.AddPoupaPlusSessionAuthentication(builder.Configuration, builder.Environment, accountSessionOptions);

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? builder.Configuration["ConnectionStrings:Postgres"]
    ?? (builder.Environment.IsDevelopment()
        ? "Host=localhost;Port=5432;Database=poupa_plus;Username=poupa;Password=poupa_dev"
        : "Host=localhost;Database=poupa_plus;Username=poupa;Password=poupa_dev");

var databaseOptions = new DatabaseOptions
{
    ConnectionString = connectionString,
    CommandTimeoutSeconds = builder.Configuration.GetValue<int?>("Database:CommandTimeoutSeconds") ?? 30
};
databaseOptions.Validate();
builder.Services.AddSingleton(databaseOptions);
builder.Services.AddSingleton<EmbeddedMigrationCatalog>();
if (isMigrationCommand)
{
    var migrationConnectionString = builder.Configuration.GetConnectionString("Migrations")
        ?? throw new InvalidOperationException("ConnectionStrings:Migrations is required for the migrate command.");
    var runtimeRoleName = builder.Configuration["Database:RuntimeRoleName"]
        ?? throw new InvalidOperationException("Database:RuntimeRoleName is required for the migrate command.");
    var migrationDatabaseOptions = new MigrationDatabaseOptions
    {
        ConnectionString = migrationConnectionString,
        RuntimeConnectionString = connectionString,
        RuntimeRoleName = runtimeRoleName,
        CommandTimeoutSeconds = builder.Configuration.GetValue<int?>("Database:MigrationCommandTimeoutSeconds") ?? 60
    };
    migrationDatabaseOptions.Validate();
    builder.Services.AddSingleton(migrationDatabaseOptions);
    builder.Services.AddSingleton<SqlMigrationRunner>();
}
builder.Services.AddSingleton<RequiredSchemaVersionValidator>();
builder.Services.AddSingleton<INpgsqlConnectionFactory, NpgsqlConnectionFactory>();
builder.Services.AddSingleton<IUnitOfWork, NpgsqlUnitOfWork>();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IReadinessProbe, PostgresReadinessProbe>();
builder.Services.AddSingleton<GetHealthStatus>();
builder.Services.AddSingleton<ICategoryRepository, NpgsqlCategoryRepository>();
builder.Services.AddScoped<ListCategories>();
builder.Services.AddScoped<CreateCategory>();
builder.Services.AddSingleton<IGoalRepository, NpgsqlGoalRepository>();
builder.Services.AddScoped<ListGoals>();
builder.Services.AddScoped<CreateGoal>();
builder.Services.AddSingleton<IPredictableIncomeRepository, NpgsqlPredictableIncomeRepository>();
builder.Services.AddScoped<ListPredictableIncomes>();
builder.Services.AddScoped<CreatePredictableIncome>();
builder.Services.AddSingleton<ITransactionRepository, NpgsqlTransactionRepository>();
builder.Services.AddSingleton<IFinancialQueryService, NpgsqlFinancialQueryService>();
builder.Services.AddScoped<ListTransactions>();
builder.Services.AddScoped<CreateTransaction>();
builder.Services.AddScoped<DeleteTransactions>();
builder.Services.AddScoped<ImportStatement>();
builder.Services.AddScoped<GetMonthlyFinancialSummary>();
builder.Services.AddScoped<GetNextMonthProjection>();
builder.Services.AddSingleton<IHouseholdRepository, NpgsqlHouseholdRepository>();
builder.Services.AddScoped<GetHousehold>();
builder.Services.AddScoped<CreateHousehold>();
builder.Services.AddScoped<ListHouseholdMembers>();
builder.Services.AddScoped<CreateHouseholdMember>();
builder.Services.AddScoped<ChangeHouseholdMemberRole>();
builder.Services.AddScoped<RemoveHouseholdMember>();
builder.Services.AddSingleton<IBudgetRepository, NpgsqlBudgetRepository>();
builder.Services.AddSingleton<ISyncRepository, NpgsqlSyncRepository>();
builder.Services.AddScoped<UpsertBudget>();
builder.Services.AddScoped<PushSyncBatch>();
builder.Services.AddSingleton<IAuthenticationRepository, NpgsqlAuthenticationRepository>();
builder.Services.AddSingleton<IAccountSessionRepository, NpgsqlAccountSessionRepository>();
builder.Services.AddSingleton<StartAccountSession>();
builder.Services.AddSingleton<ValidateAccountSession>();
builder.Services.AddSingleton<EndAccountSession>();
builder.Services.AddSingleton<EndAllAccountSessions>();
builder.Services.AddSingleton<IPasswordHasher, VersionedPasswordHasher>();
builder.Services.AddSingleton<IRecoveryTokenHasher, RecoveryTokenHasher>();
builder.Services.AddSingleton<IRecoveryTokenGenerator, RecoveryTokenGenerator>();
builder.Services.AddSingleton<LocalSignIn>();
builder.Services.AddSingleton<RegisterAccount>();
builder.Services.AddSingleton<LoginAccount>();
builder.Services.AddSingleton<RequestPasswordReset>();
builder.Services.AddSingleton<ConfirmPasswordReset>();
builder.Services.AddSingleton<ListAccounts>();
builder.Services.AddSingleton<PasswordResetEmailSender>();

var enableHttpsRedirection = builder.Configuration.GetValue<bool>("EnableHttpsRedirection");

var app = builder.Build();

if (isMigrationCommand)
{
    var result = await app.Services.GetRequiredService<SqlMigrationRunner>().ApplyAsync();
    app.Logger.LogInformation(
        "Database migrations completed. Applied {AppliedCount} migration(s): {AppliedVersions}",
        result.AppliedCount,
        string.Join(", ", result.AppliedVersions));
    return;
}

await app.Services.GetRequiredService<RequiredSchemaVersionValidator>().ValidateAsync();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (enableHttpsRedirection)
{
    app.UseHttpsRedirection();
}
app.UseCors(ApiRequestSecurityExtensions.CorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<AuthenticatedAntiforgeryMiddleware>();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/api/health", async (GetHealthStatus getHealthStatus, CancellationToken cancellationToken) =>
{
    return Results.Ok(await getHealthStatus.ExecuteAsync(cancellationToken));
});

app.MapPost("/api/auth/local", async (LocalLoginRequest request, LocalSignIn localSignIn, CancellationToken cancellationToken) =>
{
    var result = await localSignIn.ExecuteAsync(
        new LocalSignInCommand(request.Id, request.Name, request.Email),
        cancellationToken);
    if (result.IsFailure)
    {
        return Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    return Results.Ok(new LocalUser(
        result.Value.Id,
        result.Value.Name,
        result.Value.Email,
        result.Value.CreatedAt));
});

app.MapPost("/api/auth/register", async (RegisterAccountRequest request, RegisterAccount registerAccount, CancellationToken cancellationToken) =>
{
    var result = await registerAccount.ExecuteAsync(
        new RegisterAccountCommand(request.Id, request.Name, request.Email, request.Password),
        cancellationToken);
    if (result.IsFailure)
    {
        return result.Error.Type == ApplicationErrorType.Conflict
            ? Results.Conflict(new ApiError(result.Error.Code, result.Error.Message))
            : Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    var user = new LocalUser(result.Value.Id, result.Value.Name, result.Value.Email, result.Value.CreatedAt);
    return Results.Created($"/api/users/{user.Id}", user);
}).RequireRateLimiting(ApiRateLimitPolicies.Registration);

app.MapPost("/api/auth/login", async (LoginAccountRequest request, LoginAccount loginAccount, CancellationToken cancellationToken) =>
{
    var result = await loginAccount.ExecuteAsync(
        new LoginAccountCommand(request.Email, request.Password),
        cancellationToken);
    if (result.IsFailure)
    {
        return result.Error.Type == ApplicationErrorType.Unauthorized
            ? Results.Unauthorized()
            : Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    return Results.Ok(new LocalUser(
        result.Value.Id,
        result.Value.Name,
        result.Value.Email,
        result.Value.CreatedAt));
}).RequireRateLimiting(ApiRateLimitPolicies.Login);

app.MapPost("/api/auth/password-reset", async (PasswordResetRequest request, RequestPasswordReset requestPasswordReset, PasswordResetEmailSender emailSender, ILogger<Program> logger, CancellationToken cancellationToken) =>
{
    try
    {
        var result = await requestPasswordReset.ExecuteAsync(
            new RequestPasswordResetCommand(request.Email),
            cancellationToken);
        if (result.IsSuccess)
        {
            await emailSender.SendAsync(result.Value.NormalizedEmail, result.Value.Token, logger);
        }
        else if (result.Error.Type != ApplicationErrorType.NotFound)
        {
            return Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
        }
    }
    catch (Exception exception)
    {
        logger.LogWarning(exception, "Password reset request could not be completed for {Email}.", request.Email.Trim().ToLowerInvariant());
        return Results.Problem(
            title: "RESET_UNAVAILABLE",
            detail: "Não foi possível iniciar a recuperação agora. Verifique se o banco PostgreSQL está rodando e tente novamente.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    return Results.Ok(new PasswordResetResponse("Se o email existir, enviaremos as instruções de recuperação."));
}).RequireRateLimiting(ApiRateLimitPolicies.Recovery);

app.MapPost("/api/auth/password-reset/confirm", async (PasswordResetConfirmRequest request, ConfirmPasswordReset confirmPasswordReset, CancellationToken cancellationToken) =>
{
    var result = await confirmPasswordReset.ExecuteAsync(
        new ConfirmPasswordResetCommand(request.Email, request.Token, request.NewPassword),
        cancellationToken);
    if (result.IsFailure)
    {
        return Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    return Results.Ok(new PasswordResetResponse("Senha alterada com sucesso."));
}).RequireRateLimiting(ApiRateLimitPolicies.Recovery);
app.MapGet("/api/users", async (ListAccounts listAccounts, CancellationToken cancellationToken) =>
{
    var accounts = await listAccounts.ExecuteAsync(cancellationToken);
    return Results.Ok(accounts.Select(account => new LocalUser(
        account.Id,
        account.Name,
        account.Email,
        account.CreatedAt)));
}).RequireAuthorization();
app.MapPost("/api/sync/push", async (SyncPushRequest request, PushSyncBatch pushSyncBatch, CancellationToken cancellationToken) =>
{
    if (request.Items.Count == 0)
    {
        return Results.BadRequest(new ApiError("EMPTY_SYNC_BATCH", "Informe ao menos um item para sincronizar."));
    }

    var result = await pushSyncBatch.ExecuteAsync(
        new PushSyncBatchCommand(request.Items.Select(item => new SyncMutationCommand(
            item.QueueItemId,
            item.Entity,
            item.EntityId,
            item.Operation,
            item.Payload)).ToArray()),
        cancellationToken);
    return Results.Ok(result);
}).RequireRateLimiting(ApiRateLimitPolicies.Synchronization).RequireAuthorization();

app.MapGet("/api/households", async (GetHousehold getHousehold, CancellationToken cancellationToken) =>
{
    return Results.Ok(await getHousehold.ExecuteAsync(cancellationToken));
}).RequireAuthorization();

app.MapPost("/api/households", async (CreateHouseholdRequest request, CreateHousehold createHousehold, CancellationToken cancellationToken) =>
{
    var result = await createHousehold.ExecuteAsync(
        new CreateHouseholdCommand(request.Id, request.Name),
        cancellationToken);
    if (result.IsFailure)
    {
        return Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    return Results.Created($"/api/households/{result.Value.Id}", result.Value);
}).RequireAuthorization();

app.MapGet("/api/households/{householdId:guid}/members", async (Guid householdId, ListHouseholdMembers listMembers, CancellationToken cancellationToken) =>
{
    return Results.Ok(await listMembers.ExecuteAsync(
        new ListHouseholdMembersQuery(householdId),
        cancellationToken));
}).RequireAuthorization();

app.MapPost("/api/households/{householdId:guid}/members", async (Guid householdId, CreateHouseholdMemberRequest request, CreateHouseholdMember createMember, CancellationToken cancellationToken) =>
{
    var result = await createMember.ExecuteAsync(
        new CreateHouseholdMemberCommand(
            householdId,
            request.Id,
            request.Name,
            request.Email,
            request.Role),
        cancellationToken);
    if (result.IsFailure)
    {
        return Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    return Results.Created($"/api/households/{householdId}/members/{result.Value.Id}", result.Value);
}).RequireAuthorization();

app.MapGet("/api/categories", async (ListCategories listCategories, CancellationToken cancellationToken) =>
{
    var categories = await listCategories.ExecuteAsync(cancellationToken);
    return Results.Ok(categories);
}).RequireAuthorization();

app.MapPost("/api/categories", async (CreateCategoryRequest request, CreateCategory createCategory, CancellationToken cancellationToken) =>
{
    var result = await createCategory.ExecuteAsync(
        new CreateCategoryCommand(
            request.Id,
            request.Name,
            request.Color,
            request.HouseholdId),
        cancellationToken);

    if (result.IsFailure)
    {
        return Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    return Results.Created($"/api/categories/{result.Value.Id}", result.Value);
}).RequireAuthorization();

app.MapGet("/api/transactions", async (int? page, int? pageSize, int? year, int? month, ListTransactions listTransactions, CancellationToken cancellationToken) =>
{
    var result = await listTransactions.ExecuteAsync(
        new ListTransactionsQuery(page, pageSize, year, month),
        cancellationToken);
    if (result.IsFailure)
    {
        return Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    return Results.Ok(result.Value);
}).RequireAuthorization();

app.MapDelete("/api/transactions", async ([FromBody] DeleteTransactionsRequest request, DeleteTransactions deleteTransactions, CancellationToken cancellationToken) =>
{
    var result = await deleteTransactions.ExecuteAsync(
        new DeleteTransactionsCommand(request.TransactionIds),
        cancellationToken);
    if (result.IsFailure)
    {
        return Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    return Results.Ok(result.Value);
}).RequireAuthorization();

app.MapPost("/api/transactions", async (CreateTransactionRequest request, CreateTransaction createTransaction, CancellationToken cancellationToken) =>
{
    var result = await createTransaction.ExecuteAsync(
        new CreateTransactionCommand(
            request.Id,
            request.Kind,
            request.Description,
            request.Amount,
            request.CategoryId,
            request.OccurredAt),
        cancellationToken);
    if (result.IsFailure)
    {
        return Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    return Results.Created($"/api/transactions/{result.Value.Id}", result.Value);
}).RequireAuthorization();

app.MapPost("/api/imports/statement", async (StatementImportRequest request, ImportStatement importStatement, CancellationToken cancellationToken) =>
{
    var result = await importStatement.ExecuteAsync(
        new ImportStatementCommand(
            request.Transactions.Select(item => new CreateTransactionCommand(
                item.Id,
                item.Kind,
                item.Description,
                item.Amount,
                item.CategoryId,
                item.OccurredAt)).ToArray()),
        cancellationToken);
    if (result.IsFailure)
    {
        return Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    return Results.Ok(result.Value);
}).RequireAuthorization();

app.MapGet("/api/goals", async (ListGoals listGoals, CancellationToken cancellationToken) =>
{
    return Results.Ok(await listGoals.ExecuteAsync(cancellationToken));
}).RequireAuthorization();

app.MapPost("/api/goals", async (CreateGoalRequest request, CreateGoal createGoal, CancellationToken cancellationToken) =>
{
    var result = await createGoal.ExecuteAsync(
        new CreateGoalCommand(
            request.Id,
            request.Kind,
            request.Name,
            request.TargetAmount,
            request.CurrentAmount,
            request.HouseholdId),
        cancellationToken);

    if (result.IsFailure)
    {
        return Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    return Results.Created($"/api/goals/{result.Value.Id}", result.Value);
}).RequireAuthorization();

app.MapGet("/api/predictable-incomes", async (ListPredictableIncomes listIncomes, CancellationToken cancellationToken) =>
{
    return Results.Ok(await listIncomes.ExecuteAsync(cancellationToken));
}).RequireAuthorization();

app.MapPost("/api/predictable-incomes", async (CreatePredictableIncomeRequest request, CreatePredictableIncome createIncome, CancellationToken cancellationToken) =>
{
    var result = await createIncome.ExecuteAsync(
        new CreatePredictableIncomeCommand(
            request.Id,
            request.Description,
            request.Amount),
        cancellationToken);

    if (result.IsFailure)
    {
        return Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    return Results.Created($"/api/predictable-incomes/{result.Value.Id}", result.Value);
}).RequireAuthorization();

app.MapGet("/api/summaries/monthly", async (int year, int month, GetMonthlyFinancialSummary getMonthlySummary, CancellationToken cancellationToken) =>
{
    var result = await getMonthlySummary.ExecuteAsync(
        new GetMonthlySummaryQuery(year, month),
        cancellationToken);
    if (result.IsFailure)
    {
        return Results.BadRequest(new ApiError(result.Error.Code, result.Error.Message));
    }

    return Results.Ok(result.Value);
}).RequireAuthorization();

app.MapGet("/api/projections/next-month", async (GetNextMonthProjection getProjection, CancellationToken cancellationToken) =>
{
    return Results.Ok(await getProjection.ExecuteAsync(cancellationToken));
}).RequireAuthorization();

app.Run();
