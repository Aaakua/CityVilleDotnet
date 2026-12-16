using CityVilleDotnet.Api.Data;
using CityVilleDotnet.Api.Middleware;
using System.Globalization;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using CityVilleDotnet.Common.Utils;

namespace CityVilleDotnet.Api.Pages;

[Authorize]
public class GameModel(UserManager<ApplicationUser> userManager, CityVilleDbContext dbContext, IConfiguration configuration, IWebHostEnvironment environment, CompatibleSettingsSnapshot compatibilitySettings) : PageModel
{
    public static List<string> PreloadAssets =
    [
        "dialogs/MarketAssets.swf", "dialogs/Market3Assets.swf", "dialogs/ASwingAssets.swf", "dialogs/ScrollingListAssets.swf", "dialogs/InventoryAssets.swf", "dialogs/QuestAssets.swf",
        "dialogs/TooltipAssets.swf", "dialogs/PopulationAssets.swf"
    ];

    public string FriendList { get; set; } = "[]";
    public string[] AppFriendIds { get; set; } = [];
    public string Uid { get; set; } = "333";
    public string UserName { get; set; } = "Steve";
    public int Level { get; set; } = 1;
    public long ServerTime { get; set; } = 0;
    public string PictureUrl { get; set; } = "/blank.png";

    public string GameLocale => LocaleUtils.GameLocales.Contains(Request.Cookies["gameLocale"] ?? "")
        ? Request.Cookies["gameLocale"]!
        : LocaleUtils.GameLocales.Contains(CultureInfo.CurrentCulture.Name.Replace("-", "_"))
            ? CultureInfo.CurrentCulture.Name.Replace("-", "_") : "en_US";

    public string AssetLocale => System.IO.File.Exists(Path.Combine(environment.WebRootPath, "lang", $"locale_{GameLocale}.swf"))
        ? GameLocale : "en_US";

    // Explicit, per-request contingency only. Never choose a remote engine just
    // because an installed file is missing. Game assets and APIs remain local.
    public bool UseEngineCdn => Request.Query["engine"] == "cdn";
    public const string Swf2EsCdn = "https://unpkg.com/swf2es@0.1.51";
    public const string RuffleCdn = "https://unpkg.com/@ruffle-rs/ruffle@0.7.1/ruffle.js";
    public string Swf2EsModule => UseEngineCdn ? Swf2EsCdn : Url.Content("~/emulators/swf2es/dist/swf2es.js");
    public string RuffleModule => UseEngineCdn ? RuffleCdn : Url.Content("~/ruffle/ruffle.js?v=3");
    public bool HasLocalSwf2Es => System.IO.File.Exists(Path.Combine(environment.WebRootPath, "emulators", "swf2es", "dist", "swf2es.js"));

    public bool UseSwf2Es => Request.Query.TryGetValue("player", out var player)
        ? player == "swf2es"
        : configuration["DefaultFlashPlayer"] == "swf2es";

    public bool EnableCheat => configuration.GetValue<bool>("enableCheat");
    public Dictionary<string, object> RuntimeVars
    {
        get
        {
            var vars = configuration.GetSection("runtimeVars").GetChildren()
                .ToDictionary(x => x.Key, x => int.TryParse(x.Value, out var number) ? number : (object)(x.Value ?? string.Empty));
            // Opt-in diagnostic: reduce simulation load without changing saved city state.
            if (Request.Query["lite"] == "1")
            {
                vars["MAX_VISIBLE_NPCS"] = 1;
                vars["MIN_VISIBLE_NPCS"] = 0;
                vars["MAXIMUM_ACTIVE_TAXIS"] = 0;
                vars["MAXIMUM_ACTIVE_CARS"] = 0;
            }
            return vars;
        }
    }
    // Explicit lab-only A/B controls. No saved state or default configuration changes.
    private string LabTest => configuration.GetValue<bool>("LabDiagnostics:Enabled")
        ? Request.Query["labtest"].ToString() : string.Empty;

    // Default compatibility is explicitly enabled only in the isolated lab.
    // If the original terrain file returns, preserve the native loading wait.
    private bool UseWildernessCompatibility =>
        configuration.GetValue<bool>("LabDiagnostics:Enabled") &&
        configuration.GetValue<bool>("LabDiagnostics:AutoIntroWilderness") &&
        LabTest.Length == 0 &&
        !string.IsNullOrWhiteSpace(environment.WebRootPath) &&
        Directory.Exists(environment.WebRootPath) &&
        FallbackAssetMiddleware.FindCaseInsensitiveAsset(environment.WebRootPath,
            FallbackAssetMiddleware.WildernessData2) is null;

    public List<Experiment> Experiments
    {
        get
        {
            var experiments = configuration.GetSection("experiments").Get<List<Experiment>>() ?? [];
            foreach (var experiment in experiments)
            {
                if (LabTest == "popups" && experiment.Name is "cv_disable_startup_popups" or "cv_suppress_idle_dialogs")
                    experiment.Variant = 0;
                if (LabTest == "market" && experiment.Name == "cv_market_3")
                    experiment.Variant = 0;
            }
            return experiments;
        }
    }
    
    public async Task<IActionResult> OnGetAsync()
    {
        var currentUser = await userManager.GetUserAsync(User);

        if (currentUser is null)
            return RedirectToPage("/Account/Login");

        var user = await dbContext.Set<Player>()
            .AsNoTracking()
            .Include(x => x.AppUser)
            .Include(x => x!.Friends)
            .ThenInclude(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.AppUser!.Id.Equals(currentUser.Id));

        ServerTime = ServerUtils.GetCurrentTime();

        if (user is not null)
        {
            Uid = user.Snuid.ToString();
            UserName = user.Username;
            Level = user.Level;
            PictureUrl = user.ProfilePictureUrl ?? "/blank.png";
            AppFriendIds = user.Friends.Where(f => f.Status == FriendshipStatus.Accepted && f.FriendPlayer is { Snuid: not -1 }).Select(f => f.FriendPlayer!.Snuid.ToString()).Distinct().ToArray();
            FriendList = JsonSerializer.Serialize(user.GetSocialNetworkUserFriendsList($"{Request.Scheme}://{Request.Host}{Request.PathBase}"),
                new JsonSerializerOptions { WriteIndented = false });
        }
        else
        {
            UserName = currentUser.UserName ?? "Unknown";
        }

        ViewData["GameLocale"] = GameLocale;
        ViewData["PlayerName"] = UserName;
        ViewData["PlayerLevel"] = Level;
        ViewData["ProfilePictureUrl"] = PictureUrl;

        return Page();
    }

    public async Task<IActionResult> OnGetDailyRewardStatusAsync(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        var currentUser = await userManager.GetUserAsync(User);
        if (currentUser is null) return Unauthorized();
        var player = await dbContext.Set<Player>().AsNoTracking().AsSplitQuery()
            .Include(x => x.Flags).Include(x => x.InventoryItems)
            .FirstOrDefaultAsync(x => x.AppUser!.Id == currentUser.Id, ct);
        if (player is null) return NotFound();
        return new JsonResult(new { claimed = DailyRewardState.ClaimedToday(player), day = DailyRewardState.UtcDay(),
            energy = player.Energy, materials = new[] { "material_wood", "material_nails", "material_permit", "crew_bonus" }
                .ToDictionary(name => name, name => player.CountInventoryItem(name)) });
    }

    public async Task<IActionResult> OnGetTownHallAsync(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var hall = await dbContext.Set<World>().AsNoTracking()
            .Where(w => w.Player!.AppUser!.Id == user.Id && w.Type == CityVilleDotnet.Domain.Enums.WorldType.Main)
            .SelectMany(w => w.Objects.Where(o => !o.Deleted && o.StoredInId == null &&
                    (o.ItemName == "mun_townhall" || o.ItemName == "mun_townhall_2" || o.ItemName == "mun_townhall_3")),
                (w, o) => new { o.ItemName, w.Population, Staff = o.CrewMembers.Count, Actions = o.UpgradeActionCount ?? 0 })
            .OrderByDescending(x => x.ItemName).FirstOrDefaultAsync(ct);
        if (hall is null) return new JsonResult(new { level = 0 });
        var level = hall.ItemName == "mun_townhall" ? 1 : hall.ItemName == "mun_townhall_2" ? 2 : 3;
        var item = CityVilleDotnet.Common.Settings.GameSettingsManager.Instance.GetItem(hall.ItemName);
        var gate = item?.GetGates().FirstOrDefault(g => g.Name == "pre_upgrade" && g.Type == "crew");
        var staff = gate?.Keys.FirstOrDefault(k => k?.Name == "required_crew")?.Amount;
        return new JsonResult(new { level, hall.Population, hall.Staff, hall.Actions, requiredStaff = staff,
            requiredPopulation = item?.Upgrade?.Requirements?.GetValue("population"),
            requiredActions = item?.Upgrade?.GetRequiredUpgradeActions() });
    }

    private async Task<Player?> GetWallPlayer(CancellationToken ct)
    {
        var currentUser = await userManager.GetUserAsync(User);
        if (currentUser is null) return null;
        return await dbContext.Set<Player>().AsNoTracking().Include(x => x.Friends).ThenInclude(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.AppUser!.Id == currentUser.Id, ct);
    }

    private static Guid[] WallFriends(Player player) => player.Friends
        .Where(f => f.Status == FriendshipStatus.Accepted && f.FriendPlayer is { Snuid: not -1 })
        .Select(f => f.FriendPlayer!.Id).Distinct().ToArray();

    public async Task<IActionResult> OnGetWallAsync(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        var player = await GetWallPlayer(ct);
        if (player is null) return Unauthorized();
        var friends = WallFriends(player);
        var authors = friends.Append(player.Id).ToArray();
        var posts = await dbContext.Database.SqlQuery<CityWallPost>($"SELECT Id, AuthorId, AuthorName, Title, Body, CreatedUtc FROM dbo.CityWallPosts")
            .Where(p => authors.Contains(p.AuthorId)).OrderByDescending(p => p.CreatedUtc).Take(50).ToListAsync(ct);
        return new JsonResult(new { friends = friends.Length, posts });
    }

    public async Task<IActionResult> OnPostWallAsync(Guid id, string? title, string? body, CancellationToken ct)
    {
        if (id == Guid.Empty || title?.Length > 160 || body?.Length > 1000) return BadRequest();
        var player = await GetWallPlayer(ct);
        if (player is null) return Unauthorized();
        if (WallFriends(player).Length == 0) return new JsonResult(new { error = "no_friends" }) { StatusCode = 409 };
        title = (title ?? "").Trim();
        body = (body ?? "").Trim();
        var now = DateTimeOffset.UtcNow;
        // Idempotent retry: the same request cannot create a second post.
        await dbContext.Database.ExecuteSqlAsync($@"
            INSERT INTO dbo.CityWallPosts (Id, AuthorId, AuthorName, Title, Body, CreatedUtc)
            SELECT {id}, {player.Id}, {player.Username}, {title}, {body}, {now}
            WHERE NOT EXISTS (SELECT 1 FROM dbo.CityWallPosts WITH (UPDLOCK,HOLDLOCK) WHERE AuthorId = {player.Id} AND Id = {id})", ct);
        return new JsonResult(new { ok = true, id });
    }

    public async Task<IActionResult> OnGetSocialInboxAsync(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        var player = await GetWallPlayer(ct);
        if (player is null) return Unauthorized();
        var friends = player.Friends.Where(f => f.Status == FriendshipStatus.Accepted &&
            f.FriendPlayer is { Snuid: not -1 }).Select(f => new { id = f.FriendPlayer!.Snuid.ToString(),
            name = f.FriendPlayer.Username }).DistinctBy(f => f.id).OrderBy(f => f.name).ToArray();
        var inbox = await dbContext.Database.SqlQuery<CitySocialRequest>($"SELECT Id, SenderId, RecipientId, SenderName, Title, Body, CreatedUtc, IsRead FROM dbo.CitySocialRequests")
            .Where(p => p.RecipientId == player.Id).OrderByDescending(p => p.CreatedUtc).Take(50).ToListAsync(ct);
        return new JsonResult(new { friends, inbox });
    }

    public async Task<IActionResult> OnPostSocialRequestAsync(Guid id, string? recipient, string? title, string? body, CancellationToken ct)
    {
        if (id == Guid.Empty || string.IsNullOrWhiteSpace(recipient) || recipient.Length > 32 ||
            title?.Length > 160 || body?.Length > 1000 || (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(body))) return BadRequest();
        var player = await GetWallPlayer(ct);
        if (player is null) return Unauthorized();
        var target = player.Friends.FirstOrDefault(f => f.Status == FriendshipStatus.Accepted && f.FriendPlayer is { Snuid: not -1 } &&
            f.FriendPlayer.Snuid.ToString() == recipient)?.FriendPlayer;
        if (target is null || target.Id == player.Id) return new JsonResult(new { error = "not_friend" }) { StatusCode = 409 };
        title = (title ?? "").Trim();
        body = (body ?? "").Trim();
        var now = DateTimeOffset.UtcNow;
        await dbContext.Database.ExecuteSqlAsync($@"
            INSERT INTO dbo.CitySocialRequests (Id, SenderId, RecipientId, SenderName, Title, Body, CreatedUtc)
            SELECT {id}, {player.Id}, {target.Id}, {player.Username}, {title}, {body}, {now}
            WHERE NOT EXISTS (SELECT 1 FROM dbo.CitySocialRequests WITH (UPDLOCK,HOLDLOCK) WHERE SenderId = {player.Id} AND Id = {id})", ct);
        return new JsonResult(new { ok = true, id });
    }

    public async Task<IActionResult> OnPostReadSocialRequestAsync(Guid id, Guid sender, CancellationToken ct)
    {
        var player = await GetWallPlayer(ct);
        if (player is null) return Unauthorized();
        var changed = await dbContext.Database.ExecuteSqlAsync($"UPDATE dbo.CitySocialRequests SET IsRead = 1 WHERE Id = {id} AND SenderId = {sender} AND RecipientId = {player.Id}", ct);
        return changed == 1 ? new JsonResult(new { ok = true }) : NotFound();
    }

    public string BuildFlashVars()
    {
        var locale = AssetLocale;

        var flashVars = new Dictionary<string, string>()
        {
            ["optimizePreloader"] = "true",
            ["preImageCopy"] = "",
            ["preImageUrl"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/assets/Loader_europeandistrict_507.png",
            ["serverTime"] = $"{ServerTime}",
            ["swfLocation"] = "Game.2012.swf",
            ["zySnid"] = "0",
            ["zySnuid"] = $"{Uid}",
            ["zyUid"] = $"{Uid}",
            ["zyAuthHash"] = $"{Uid}",
            ["zySig"] = $"{Uid}",
            ["static_asset_prefix"] = "",
            ["app_fb_proxy_url"] = "",
            ["flashRevision"] = "26346",
            ["generateSchema"] = "1",
            ["sn_app_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/Game",
            ["snapiEnable"] = "1",
            ["game_config_url"] = LabTest switch
            {
                "original" => $"{Request.Scheme}://{Request.Host}{Request.PathBase}/gameSettings.xml?v=lab-original",
                "wilderness" => compatibilitySettings.IntroWildernessProbeUrl(Request),
                _ => UseWildernessCompatibility ? compatibilitySettings.IntroWildernessProbeUrl(Request) : compatibilitySettings.Url(Request)
            },
            ["quest_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/questSettings.compat.xml?v=governor1",
            ["effects_config_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/effectsConfig.xml",
            ["font_mapper_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/FontMapper.swf",
            ["localization_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/lang/locale_{locale}.swf",
            ["bootstrap_config_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/bootstrap.xml",
            ["amf_settings_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/settings.amf.z",
            ["embedded_art_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/EmbeddedArt.swf",
            ["static_asset_urls"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/",
            ["asset_urls"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/",
            ["app_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/",
            ["asset_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/assets/",
            ["preloaded_asset_urls"] = string.Join(",", PreloadAssets.Select(x => $"{Request.Scheme}://{Request.Host}{Request.PathBase}/assets/{x}")),
            ["pollTimeSeconds"] = Request.Query["lite"] == "1" ? "5" : "1",
            ["locale"] = locale,
        };

        // Page options must not override server-generated identity or resource endpoints.

        if (Request.Query.TryGetValue("rev", out var rev) && rev.ToString().Length is > 0 and <= 10 && rev.ToString().All(char.IsAsciiDigit))
        {
            var revision = Request.Query["rev"].ToString();
            
            flashVars["swfLocation"] = $"Game_rev{revision}.swf";
            flashVars["game_config_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/gameSettings_rev{revision}.xml";
            flashVars["quest_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/questSettings_rev{revision}.xml";
            flashVars["amf_settings_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/settings_rev{revision}.amf.z";
        }

        if (Request.Cookies["nativeFlash"] == "1" && !Request.Query.ContainsKey("disableCache") && !Request.Query.ContainsKey("rev") && !UseSwf2Es)
        {
            flashVars["zcache_gameswf_gamesettings"] = "true";
            flashVars["zcache_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/zcache/ZCache.swf";
            flashVars["zcache_namespace"] = "cityville";
            flashVars["zcache_max_frame_time"] = "12";
        }

        return string.Join("&", flashVars.Select(kvp => $"{kvp.Key}={kvp.Value}"));
    }
}

public class Experiment
{
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
    [JsonPropertyName("variant")] public int Variant { get; set; }
}
public sealed class CityWallPost
{
    public Guid Id { get; set; }
    public Guid AuthorId { get; set; }
    public string AuthorName { get; set; } = "";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTimeOffset CreatedUtc { get; set; }
}

public sealed class CitySocialRequest
{
    public Guid Id { get; set; }
    public Guid SenderId { get; set; }
    public Guid RecipientId { get; set; }
    public string SenderName { get; set; } = "";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTimeOffset CreatedUtc { get; set; }
    public bool IsRead { get; set; }
}
