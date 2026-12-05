using System.Text;
using System.Text.Json.Serialization;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Events;
using ChemistryCardGame.Core.Gameplay;
using ChemistryCardGame.Core.Rooms;
using ChemistryCardGame.Infrastructure.Catalog;
using ChemistryCardGame.Infrastructure.Persistence;
using ChemistryCardGame.Infrastructure.Security;
using ChemistryCardGame.Infrastructure.Storage;
using ChemistryCardGame.WebApi.Middleware;
using ChemistryCardGame.WebApi.Realtime;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var hasCliUrls = args.Any(a => a.StartsWith("--urls", StringComparison.OrdinalIgnoreCase));
var aspNetUrls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS");
var cloudPort = Environment.GetEnvironmentVariable("PORT");
if (!hasCliUrls && string.IsNullOrWhiteSpace(aspNetUrls) && !string.IsNullOrWhiteSpace(cloudPort))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{cloudPort}");
}

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddSignalR()
    .AddJsonProtocol(opts =>
    {
        opts.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var defaultOrigins = new List<string>
        {
            "http://localhost:5173",
            "http://127.0.0.1:5173",
            "http://localhost:5090",
            "http://127.0.0.1:5090"
        };
        var extraOrigins = builder.Configuration["Cors:AllowedOrigins"];
        if (!string.IsNullOrWhiteSpace(extraOrigins))
        {
            defaultOrigins.AddRange(extraOrigins
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        policy.WithOrigins(defaultOrigins.Distinct(StringComparer.OrdinalIgnoreCase).ToArray())
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddDbContextFactory<GameDbContext>((sp, options) =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var conn = cfg.GetConnectionString("DefaultConnection") ?? "Data Source=chemistry_nhom2.db";
    options.UseSqlite(conn);
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IConfiguration>((options, cfg) =>
    {
        var secret = cfg["Jwt:Secret"];
        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
            secret = JwtTokenGenerator.DefaultDevSecret;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = cfg["Jwt:Issuer"] ?? "ChemistryCardGame.WebApi",
            ValidAudience = cfg["Jwt:Audience"] ?? "ChemistryCardGame.Client",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
            ClockSkew = TimeSpan.FromSeconds(10)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/game"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// === COMPOSITION ROOT ===
builder.Services.AddSingleton<IRandomProvider, SecureRandomProvider>();
builder.Services.AddSingleton<IClockProvider, SystemClockProvider>();
builder.Services.AddSingleton<ICardFactory, CardFactory>();
builder.Services.AddSingleton<DeckValidator>();
builder.Services.AddSingleton<DeckShuffler>();

builder.Services.AddSingleton<IGameDataCatalog>(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    return new JsonGameDataCatalog(
        cfg["GameData:DataDirectory"],
        sp.GetRequiredService<ICardFactory>(),
        sp.GetRequiredService<DeckValidator>());
});
builder.Services.AddSingleton<IDeckProvider>(sp => sp.GetRequiredService<IGameDataCatalog>());

// Core Gameplay (TV1)
builder.Services.AddSingleton<SynthesisResolver>();
builder.Services.AddSingleton<CombatResolver>();
builder.Services.AddSingleton<EffectResolver>();
builder.Services.AddSingleton<QuestionResolver>();

// Observer Bridge (TV1 ↔ TV2)
builder.Services.AddSingleton<SignalRMatchNotifier>();
builder.Services.AddSingleton<IRealtimeMatchNotifier>(sp => sp.GetRequiredService<SignalRMatchNotifier>());
builder.Services.AddSingleton<IGameEventPublisher>(sp =>
{
    var pub = new MatchEventPublisher();
    pub.Subscribe(sp.GetRequiredService<SignalRMatchNotifier>());
    return pub;
});

builder.Services.AddSingleton<RuleEngine>();

// Infrastructure & Application (TV2)
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddSingleton<ITokenGenerator, JwtTokenGenerator>();
builder.Services.AddSingleton<IPlayerRepository, EfPlayerRepository>();
builder.Services.AddSingleton<ICustomDeckRepository, EfCustomDeckRepository>();
builder.Services.AddSingleton<IUnlockCollectionRepository, EfUnlockCollectionRepository>();
builder.Services.AddSingleton<IMatchHistoryRepository, EfMatchHistoryRepository>();
builder.Services.AddSingleton<ISaveStorage>(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var savesDir = cfg["GameData:SavesDirectory"] ?? "saves";
    return new JsonMatchSaveStorage(savesDir, sp.GetRequiredService<IDbContextFactory<GameDbContext>>());
});
builder.Services.AddSingleton<IAiStrategyFactory, AiStrategyFactory>();
builder.Services.AddSingleton<MatchmakingEngine>(sp =>
    new MatchmakingEngine(sp.GetRequiredService<IGameDataCatalog>().Balance));

builder.Services.AddSingleton<DeckAndCollectionService>();
builder.Services.AddSingleton<AuthAndProfileService>();
builder.Services.AddSingleton<MatchOrchestratorService>(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var aiDelayMs = cfg.GetValue<int?>("GameData:AiPreAttackDelayMs") ?? 2500;
    return new MatchOrchestratorService(
        sp.GetRequiredService<RuleEngine>(),
        sp.GetRequiredService<IGameDataCatalog>(),
        sp.GetRequiredService<IPlayerRepository>(),
        sp.GetRequiredService<IMatchHistoryRepository>(),
        sp.GetRequiredService<ISaveStorage>(),
        sp.GetRequiredService<IRealtimeMatchNotifier>(),
        sp.GetRequiredService<IAiStrategyFactory>(),
        sp.GetRequiredService<IRandomProvider>(),
        sp.GetRequiredService<IClockProvider>(),
        aiDelayMs,
        sp.GetRequiredService<DeckAndCollectionService>(),
        sp.GetRequiredService<IUnlockCollectionRepository>());
});
builder.Services.AddSingleton<RoomAndMatchmakingService>();
builder.Services.AddHostedService<MatchTimeoutBackgroundService>();

var app = builder.Build();

// Khởi tạo SQLite + tự động nâng cấp schema + kiểm định toàn bộ 224 thẻ & 100 câu hỏi ngay lúc startup
using (var scope = app.Services.CreateScope())
{
    var cfg = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var conn = cfg.GetConnectionString("DefaultConnection") ?? "Data Source=chemistry_nhom2.db";
    var sqliteBuilder = new SqliteConnectionStringBuilder(conn);
    if (!string.IsNullOrWhiteSpace(sqliteBuilder.DataSource) &&
        !string.Equals(sqliteBuilder.DataSource, ":memory:", StringComparison.OrdinalIgnoreCase))
    {
        var dbDir = Path.GetDirectoryName(Path.GetFullPath(sqliteBuilder.DataSource));
        if (!string.IsNullOrWhiteSpace(dbDir))
            Directory.CreateDirectory(dbDir);
    }

    var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<GameDbContext>>();
    await using var db = await dbFactory.CreateDbContextAsync();
    await db.EnsureSchemaUpgradedAsync();

    _ = scope.ServiceProvider.GetRequiredService<IGameDataCatalog>();
}

app.UseForwardedHeaders();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", (IGameDataCatalog catalog) => Results.Ok(new
{
    status = "healthy",
    product = "Mind Duel · Hóa Học Chiến Thuật V3 (224 thẻ · 100 câu hỏi)",
    totalCards = catalog.GetAllCards().Count,
    standardMain = catalog.StandardDeckDto.MainDeckSize,
    totalCompounds = catalog.TotalCompoundCount,
    presetDeckCount = catalog.PresetDecks.Count,
    totalQuestions = catalog.GetAllQuestions().Count
}));

app.MapControllers();
app.MapHub<GameHub>("/hubs/game");
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program { }
