using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using System.Security.Claims;
using System.Text.Json.Serialization;
using LostFound.Api;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

// Самопроверка контейнера (как в S08): тот же dll делает запрос к /health.
if (args.Length == 1 && args[0] == "--healthcheck")
{
    try
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        using var response = await client.GetAsync("http://127.0.0.1:8080/health");
        Environment.ExitCode = response.IsSuccessStatusCode ? 0 : 1;
    }
    catch (HttpRequestException) { Environment.ExitCode = 1; }
    catch (TaskCanceledException) { Environment.ExitCode = 1; }
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<Store>();
builder.Services.AddSingleton<Tokens>();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<Tokens>((options, tokens) =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = tokens.ValidationParameters();
    });

// Всё, что не помечено AllowAnonymous, требует входа (запрет по умолчанию).
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("User", p => p.RequireRole(nameof(Role.User)))
    .AddPolicy("Staff", p => p.RequireRole(nameof(Role.Staff)))
    .AddPolicy("Responsible", p => p.RequireRole(nameof(Role.Responsible)))
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

var app = builder.Build();

// Демо-данные включаются только явной настройкой DemoSeed:Password
// (appsettings.Development.json для тестов, переменная окружения для стенда).
var demoPassword = app.Configuration["DemoSeed:Password"];
if (!string.IsNullOrEmpty(demoPassword))
{
    app.Logger.LogWarning("Включены демонстрационные учётные записи и данные");
    Seed.Fill(app.Services.GetRequiredService<Store>(), demoPassword);
}

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers.CacheControl = "no-store";
    await next();
});

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

// ---------- Вход ----------

app.MapPost("/api/auth/login", (LoginRequest request, Store store, Tokens tokens) =>
{
    if (string.IsNullOrEmpty(request.Login) || string.IsNullOrEmpty(request.Password))
        return Results.Unauthorized();

    var account = store.CheckPassword(request.Login, request.Password);
    if (account is null) return Results.Unauthorized();

    return Results.Ok(new { accessToken = tokens.Create(account), tokenType = "Bearer" });
}).AllowAnonymous().RequireRateLimiting("login");

// ---------- Находки ----------

// Каталог. Пользователь видит только вещи на хранении и без примет.
app.MapGet("/api/items", (ClaimsPrincipal user, Store store) =>
{
    var items = store.Items();
    if (IsStaff(user))
        return Results.Ok(items.Select(ItemStaffDto.From));

    return Results.Ok(items.Where(i => i.Status == ItemStatus.Stored).Select(ItemPublicDto.From));
});

app.MapGet("/api/items/{id:int}", (int id, ClaimsPrincipal user, Store store) =>
{
    var item = store.FindItem(id);
    if (item is null || (!IsStaff(user) && item.Status != ItemStatus.Stored))
        return Results.NotFound();

    return IsStaff(user)
        ? Results.Ok(ItemStaffDto.From(item))
        : Results.Ok(ItemPublicDto.From(item));
});

app.MapPost("/api/items", (NewItemRequest request, ClaimsPrincipal user, Store store) =>
{
    var error = Check(request.Category, "category", 50)
        ?? Check(request.FoundPlace, "foundPlace", 100)
        ?? Check(request.PublicDescription, "publicDescription", 300)
        ?? Check(request.HiddenDetails, "hiddenDetails", 500);
    if (error is not null) return Results.BadRequest(new { error });

    if (request.FoundOn is null || request.FoundOn > DateOnly.FromDateTime(DateTime.UtcNow))
        return Results.BadRequest(new { error = "foundOn: дата обязательна и не может быть в будущем" });

    var item = store.AddItem(new FoundItem
    {
        Category = request.Category!.Trim(),
        FoundPlace = request.FoundPlace!.Trim(),
        FoundOn = request.FoundOn.Value,
        PublicDescription = request.PublicDescription!.Trim(),
        HiddenDetails = request.HiddenDetails!.Trim(),
        RegisteredBy = Me(user)
    });
    return Results.Created($"/api/items/{item.Id}", ItemStaffDto.From(item));
}).RequireAuthorization("Staff");

// Заявки на одну вещь видит только ответственный.
app.MapGet("/api/items/{id:int}/claims", (int id, Store store) =>
{
    if (store.FindItem(id) is null) return Results.NotFound();
    return Results.Ok(store.ClaimsForItem(id).Select(ClaimDto.From));
}).RequireAuthorization("Responsible");

// ---------- Заявки ----------

app.MapPost("/api/claims", (NewClaimRequest request, ClaimsPrincipal user, Store store) =>
{
    var error = Check(request.Description, "description", 500)
        ?? Check(request.Contact, "contact", 100);
    if (error is not null) return Results.BadRequest(new { error });

    var claim = new OwnershipClaim
    {
        ItemId = request.ItemId,
        Owner = Me(user),
        Description = request.Description!.Trim(),
        Contact = request.Contact!.Trim(),
        CreatedAt = DateTimeOffset.UtcNow
    };
    return store.TryAddClaim(claim) switch
    {
        AddClaimResult.ItemNotFound => Results.NotFound(),
        AddClaimResult.ItemIssued => Results.Conflict(new { error = "Вещь уже выдана" }),
        AddClaimResult.Duplicate => Results.Conflict(new { error = "У вас уже есть заявка на эту вещь" }),
        _ => Results.Created($"/api/claims/{claim.Id}", ClaimDto.From(claim))
    };
}).RequireAuthorization("User");

app.MapGet("/api/claims/my", (ClaimsPrincipal user, Store store) =>
    Results.Ok(store.ClaimsOf(Me(user)).Select(ClaimDto.From)));

// Чужая заявка выглядит так же, как несуществующая: 404.
app.MapGet("/api/claims/{id:int}", (int id, ClaimsPrincipal user, Store store) =>
{
    var claim = store.FindClaim(id);
    if (claim is null) return Results.NotFound();

    var allowed = claim.Owner == Me(user) || user.IsInRole(nameof(Role.Responsible));
    return allowed ? Results.Ok(ClaimDto.From(claim)) : Results.NotFound();
});

app.MapPost("/api/claims/{id:int}/approve", (int id, DecisionRequest? request, ClaimsPrincipal user, Store store) =>
{
    var comment = request?.Comment?.Trim();
    if (comment is { Length: > 300 })
        return Results.BadRequest(new { error = "comment: не длиннее 300 символов" });

    return store.Approve(id, Me(user), comment) switch
    {
        ApproveResult.Ok => Results.Ok(ClaimDto.From(store.FindClaim(id)!)),
        ApproveResult.ClaimNotFound => Results.NotFound(),
        ApproveResult.ClaimNotPending => Results.Conflict(new { error = "Заявка уже рассмотрена" }),
        _ => Results.Conflict(new { error = "Вещь уже выдана" })
    };
}).RequireAuthorization("Responsible");

app.MapPost("/api/claims/{id:int}/reject", (int id, DecisionRequest request, ClaimsPrincipal user, Store store) =>
{
    var error = Check(request.Comment, "comment", 300);
    if (error is not null) return Results.BadRequest(new { error });

    if (store.FindClaim(id) is null) return Results.NotFound();
    if (!store.Reject(id, Me(user), request.Comment!.Trim()))
        return Results.Conflict(new { error = "Заявка уже рассмотрена" });

    return Results.Ok(ClaimDto.From(store.FindClaim(id)!));
}).RequireAuthorization("Responsible");

app.Run();

static string Me(ClaimsPrincipal user) => user.Identity?.Name ?? "";

static bool IsStaff(ClaimsPrincipal user) =>
    user.IsInRole(nameof(Role.Staff)) || user.IsInRole(nameof(Role.Responsible));

// Обязательное непустое поле с ограничением длины.
static string? Check(string? value, string field, int maxLength)
{
    if (string.IsNullOrWhiteSpace(value)) return $"{field}: поле обязательно";
    if (value.Trim().Length > maxLength) return $"{field}: не длиннее {maxLength} символов";
    return null;
}

public partial class Program;
