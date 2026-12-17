using System.Globalization;
using System.IO.Compression;
using System.Threading.RateLimiting;
using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Common.Identity;
using CityVilleDotnet.Api.Common.Logging;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using CityVilleDotnet.Api.Data;
using CityVilleDotnet.Api.Middleware;
using CityVilleDotnet.Common.Global;
using CityVilleDotnet.Common.Utils;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using System.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder();

// Store session protection keys in a dedicated persistent local Docker volume when configured.
var keyPath = builder.Configuration["DataProtection:KeyPath"];
if (!string.IsNullOrWhiteSpace(keyPath))
{
    Directory.CreateDirectory(keyPath);
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keyPath))
        .SetApplicationName("CityVille2012");
}

builder.Services.AddDbContextPool<CityVilleDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("Database")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 2;

        options.User.RequireUniqueEmail = false;
    })
    .AddEntityFrameworkStores<CityVilleDbContext>()
    .AddClaimsPrincipalFactory<PlayerClaimsPrincipalFactory>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    // Optional isolated local test instance; default production cookie is unchanged.
    var cookieName = builder.Configuration["Authentication:CookieName"];
    if (!string.IsNullOrWhiteSpace(cookieName))
        options.Cookie.Name = cookieName;

    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
});

var antiforgeryCookieName = builder.Configuration["Authentication:AntiforgeryCookieName"];
if (!string.IsNullOrWhiteSpace(antiforgeryCookieName))
    builder.Services.AddAntiforgery(options => options.Cookie.Name = antiforgeryCookieName);

var discordClientId = builder.Configuration["Discord:ClientId"];

if (!string.IsNullOrEmpty(discordClientId))
{
    builder.Services.AddAuthentication().AddDiscord(options =>
    {
        options.ClientId = discordClientId;
        options.ClientSecret = builder.Configuration["Discord:ClientSecret"]!;
        options.CorrelationCookie.SameSite = SameSiteMode.Lax;
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Events.OnRemoteFailure = context =>
        {
            var callback = context.Properties?.RedirectUri ?? "/Account/ExternalLogin?handler=Callback";
            context.Response.Redirect(QueryHelpers.AddQueryString(callback, "remoteError", context.Failure?.Message ?? "error"));
            context.HandleResponse();
            return Task.CompletedTask;
        };
    });
}

builder.Services.AddScoped<PlayerRegistrationService>();
builder.Services.AddSingleton<ProfilePictureStorage>();
builder.Services.AddHttpClient();
builder.Services.AddScoped<IAuthorizationHandler, AdminAuthorizationHandler>();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AdminPolicy.Name, policy => policy.RequireAuthenticatedUser().AddRequirements(new AdminRequirement()));

builder.Services.AddSingleton<LogFileReader>();
builder.Services.AddSingleton(sp => new CompatibleSettingsSnapshot(CompatibleGameSettings.Build(
    sp.GetRequiredService<IWebHostEnvironment>().WebRootPath,
    sp.GetRequiredService<ILogger<CompatibleSettingsSnapshot>>())));

builder.Services.AddRazorPages(options => options.Conventions.AuthorizeFolder("/Admin", AdminPolicy.Name)).AddViewLocalization();
builder.Services.AddFastEndpoints();
builder.Services.AddHttpContextAccessor();

builder.Services.ConfigureHttpJsonOptions(options => { options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()); });
builder.Services.Configure<JsonOptions>(options => { options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()); });

builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(o => o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);

builder.Services.AddLocalization();

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = LocaleUtils.SupportedLocales.Select(x => new CultureInfo(x)).ToList();

    options.DefaultRequestCulture = new RequestCulture("en-US");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
});

var executingAssembly = Assembly.GetExecutingAssembly();
var serviceTypes = executingAssembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && t.IsSubclassOf(typeof(AmfService)));

foreach (var type in serviceTypes)
{
    builder.Services.AddScoped(type);
}

GatewayService.InitializeHandlers(executingAssembly);

builder.Services.AddValidatorsFromAssembly(executingAssembly);

ValidatorOptions.Global.LanguageManager.Culture = new System.Globalization.CultureInfo("en");

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["text/xml", "application/xml", "application/x-amf"]);
});

builder.Services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var path = context.Request.Path.Value ?? string.Empty;

        if (path.StartsWith("/assets", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".swf", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".js", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".css", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith("gateway.php", StringComparison.OrdinalIgnoreCase)
           )
        {
            return RateLimitPartition.GetNoLimiter(string.Empty);
        }

        var remoteIp = context.Request.Headers["CF-Connecting-IP"].FirstOrDefault()
                       ?? context.Request.Headers["X-Forwarded-For"].FirstOrDefault()?.Split(',', StringSplitOptions.TrimEntries).FirstOrDefault()
                       ?? context.Connection.RemoteIpAddress?.ToString()
                       ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(remoteIp, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = Math.Clamp(builder.Configuration.GetValue("RateLimitPerMinute", 50), 10, 300),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });
});

builder.Host.UseSerilog((context, configuration) => configuration.ReadFrom.Configuration(context.Configuration));

var app = builder.Build();

var forwardedHeaders = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedProto };
forwardedHeaders.KnownIPNetworks.Clear();
forwardedHeaders.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeaders);

app.UseExceptionHandler("/Error");

app.UseResponseCompression();

// Record slow requests without dumping their bodies, credentials or cookies.
app.Use(async (ctx, next) =>
{
    var timer = Stopwatch.StartNew();
    try { await next(ctx); }
    finally
    {
        if (timer.ElapsedMilliseconds >= 500)
            app.Logger.LogInformation("Slow HTTP {Method} {Path}: {Status} in {ElapsedMs} ms",
                ctx.Request.Method, ctx.Request.Path.Value, ctx.Response.StatusCode, timer.ElapsedMilliseconds);
    }
});
app.UseMiddleware<CachedImageRecovery>();
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = LegacyVideoAssets.CreateContentTypeProvider(),
    OnPrepareResponse = ctx =>
    {
        if (ctx.Context.Request.Path.StartsWithSegments("/assets"))
        {
            ctx.Context.Response.Headers.CacheControl = "public, max-age=2592000";
        }
    }
});
app.UseMiddleware<FallbackAssetMiddleware>();
app.UseRateLimiter();
app.UseRouting();
app.MapGet("/", () => Results.Redirect("/Game"));
app.MapRazorPages();
app.UseAuthentication();
app.UseAuthorization();

app.UseFastEndpoints();

var options = app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>();
app.UseRequestLocalization(options.Value);

StaticLogger.Configure(app.Services.GetRequiredService<ILoggerFactory>());

using var scope = app.Services.CreateScope();
await using var context = scope.ServiceProvider.GetRequiredService<CityVilleDbContext>();
// Docker Desktop can resume containers before SQL is ready. Probe master only:
// the application database may legitimately be absent on the first installation.
if (context.Database.IsSqlServer())
{
    var probe = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(context.Database.GetConnectionString())
    {
        InitialCatalog = "master", ConnectTimeout = 4, Pooling = false, ConnectRetryCount = 0
    };
    for (var attempt = 1; ; attempt++)
    {
        await using var sql = new Microsoft.Data.SqlClient.SqlConnection(probe.ConnectionString);
        try
        {
            await sql.OpenAsync(app.Lifetime.ApplicationStopping);
            break;
        }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (attempt < 12 && ex.Number != 18456)
        {
            app.Logger.LogWarning("Waiting for SQL Server before migration, attempt {Attempt}/12", attempt);
            await Task.Delay(TimeSpan.FromSeconds(3), app.Lifetime.ApplicationStopping);
        }
    }
}
await context.Database.MigrateAsync();

// Independent additive wall storage: no existing city tables or saves are altered.
if (context.Database.IsSqlServer())
    await context.Database.ExecuteSqlRawAsync("""
        IF OBJECT_ID(N'dbo.CityWallPosts', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.CityWallPosts (
                Id uniqueidentifier NOT NULL,
                AuthorId uniqueidentifier NOT NULL,
                AuthorName nvarchar(256) NOT NULL,
                Title nvarchar(160) NOT NULL,
                Body nvarchar(1000) NOT NULL,
                CreatedUtc datetimeoffset NOT NULL,
                CONSTRAINT PK_CityWallPosts PRIMARY KEY (AuthorId, Id)
            );
            CREATE INDEX IX_CityWallPosts_AuthorDate ON dbo.CityWallPosts (AuthorId, CreatedUtc DESC);
        END
        """);

if (context.Database.IsSqlServer())
    await context.Database.ExecuteSqlRawAsync("""
        IF OBJECT_ID(N'dbo.CitySocialRequests', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.CitySocialRequests (
                Id uniqueidentifier NOT NULL,
                SenderId uniqueidentifier NOT NULL,
                RecipientId uniqueidentifier NOT NULL,
                SenderName nvarchar(256) NOT NULL,
                Title nvarchar(160) NOT NULL,
                Body nvarchar(1000) NOT NULL,
                CreatedUtc datetimeoffset NOT NULL,
                IsRead bit NOT NULL DEFAULT 0,
                CONSTRAINT PK_CitySocialRequests PRIMARY KEY (SenderId, Id),
                CONSTRAINT CK_CitySocialRequests_DifferentPlayers CHECK (SenderId <> RecipientId)
            );
            CREATE INDEX IX_CitySocialRequests_RecipientDate ON dbo.CitySocialRequests (RecipientId, CreatedUtc DESC);
        END
        """);

if (builder.Configuration.GetValue<bool>("DisableDatabaseAutoClose") && context.Database.IsSqlServer())
{
    await context.Database.ExecuteSqlRawAsync("IF EXISTS (SELECT 1 FROM sys.databases WHERE database_id = DB_ID() AND is_auto_close_on = 1) ALTER DATABASE CURRENT SET AUTO_CLOSE OFF;");
}

var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

ServerUtils.CheckRequiredFiles(logger);

GameSettingsManager.Instance.Initialize(scope.ServiceProvider.GetRequiredService<ILogger<GameSettingsManager>>());
var questPath = Path.Combine(app.Environment.WebRootPath,"questSettings.xml");
var questOriginal = File.Exists(questPath) ? File.ReadAllBytes(questPath) : null;
var questCompatible = questOriginal is null ? null : GovernorQuestCompatibility.Normalize(questOriginal);
QuestSettingsManager.Instance.Initialize(scope.ServiceProvider.GetRequiredService<ILogger<QuestSettingsManager>>(),questPath,questCompatible);
if (questCompatible is not null)
{
    var clientQuests = TimeCapsuleLetter.ForClient(questCompatible, app.Environment.WebRootPath, app.Logger);
    app.MapGet("/questSettings.compat.xml",(HttpContext ctx) =>
    {
        ctx.Response.Headers.CacheControl="no-store";
        return Results.File(clientQuests,"application/xml");
    });
}

var compatibilitySettings = app.Services.GetRequiredService<CompatibleSettingsSnapshot>();
app.MapGet("/gameSettings.compat.xml", (HttpContext context) => compatibilitySettings.Response(context));
if (builder.Configuration.GetValue<bool>("LabDiagnostics:Enabled"))
{
    var probe = compatibilitySettings.IntroWildernessProbe;
    if (probe is not null)
        app.MapGet("/gameSettings.lab-wilderness.xml", (HttpContext context) => probe.Response(context));
}

await SamanthaSeeder.SeedAsync(app.Services);

logger.LogInformation("Version {InformationalVersion} loaded", Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

app.Run();