using CityVilleDotnet.Api.Data;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace CityVilleDotnet.Api.Pages;

[Authorize]
public sealed class NativeModel(UserManager<ApplicationUser> users, CityVilleDbContext db, IConfiguration configuration, CompatibleSettingsSnapshot settings) : PageModel
{
    internal const string NativeContentSecurityPolicy = "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data: blob:; font-src 'self'; media-src 'self' blob:; connect-src 'self'; object-src 'none'; base-uri 'none'; frame-ancestors 'self'; form-action 'self'";

    public IActionResult OnGet()
    {
        Response.Headers.CacheControl = "no-store";
        // The native page has no Flash or CDN dependency. Enforce local runtime
        // requests in the browser rather than trusting archived metadata.
        Response.Headers["Content-Security-Policy"] = NativeContentSecurityPolicy;
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return configuration.GetValue<bool>("NativeClient:Enabled") ? Page() : NotFound();
    }

    public async Task<IActionResult> OnGetSnapshotAsync(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        if (!configuration.GetValue<bool>("NativeClient:Enabled")) return NotFound();
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();

        // The authenticated identity is the only selector. No other player's id
        // or world can be supplied; do not call the mutating legacy DTO mapper.
        var player = await db.Set<Player>().AsNoTracking().AsSplitQuery()
            .Include(p => p.Worlds.Where(w => w.Type == WorldType.Main)).ThenInclude(w => w.MapRects)
            .Include(p => p.Worlds.Where(w => w.Type == WorldType.Main)).ThenInclude(w => w.Objects)
            .Include(p => p.Worlds.Where(w => w.Type == WorldType.Main)).ThenInclude(w => w.MacroObjects)
            .Include(p => p.InventoryItems.Where(i => i.StorageType == null))
            .Include(p => p.Quests)
            .SingleOrDefaultAsync(p => p.AppUser!.Id == user.Id, ct);
        var world = player?.Worlds.SingleOrDefault(w => w.Type == WorldType.Main);
        if (player is null || world is null) return NotFound();
        var snapshot = NativeCitySnapshot.From(player, world, o =>
        {
            var item = GameSettingsManager.Instance.GetItem(o.GetItemName());
            return item is null ? (0, 0) : o.GetSize(item);
        }, o =>
        {
            var item = GameSettingsManager.Instance.GetItem(o.GetItemName());
            if (item is null || item.GrowTime is not { } grow) return null;
            var rules = GameSettingsManager.Instance.GetSettings();
            var duration = grow * (rules.InGameDaySeconds * 1000.0) * rules.GrowMultiplier;
            if (!double.IsFinite(duration) || duration <= 0) return null;
            int? cost = int.TryParse(item.EnergyCost?.Harvest, out var parsed) && parsed >= 0 ? parsed : null;
            return new NativeHarvestRule(duration, cost, item.CoinYield);
        });
        var names = snapshot.Objects.SelectMany(o => new[] { o.ItemName, o.EffectiveItemName ?? o.ItemName, o.TargetBuildingName ?? o.ItemName }).Concat(world.MacroObjects.Select(m=>m.ParentItemName)).Distinct(StringComparer.Ordinal).ToArray();
        var catalog = settings.NativeVisuals.Value;
        var visualItems = catalog.ForItems(names);
        return new JsonResult(snapshot with { ServerTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds(), ServerTimeMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), VisualItems = visualItems, MaterialCounts = NativeMaterialCount.ForGates(visualItems, player.InventoryItems), UpgradeChains = catalog.ForUpgradeChains(names), QuestDiagnostics = NativeQuestDiagnostic.From(QuestSettingsManager.Instance.GetAllQuests(),player.Quests), GovernorCampaign = settings.GovernorSaga.Value?.Inspect(QuestSettingsManager.Instance.GetAllQuests(),player.Quests), SavedMacros=world.MacroObjects.Select(m=>new NativeSavedMacro(m.Name,m.ParentItemName,snapshot.Objects.Where(o=>o.ParentMacroObjectId==m.Name).Select(o=>o.Id).ToArray())).ToArray() },
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }
}

public sealed record NativeCitySnapshot(int Version, string CityName, int Level, int Gold, int Cash, int Energy,
    int Goods, int Population, int PopulationCap, int SizeX, int SizeY,
    NativeRect[] Rects, NativeObject[] Objects)
{
    public long? ServerTime { get; init; }
    public long? ServerTimeMs { get; init; }
    public NativeVisualItem[] VisualItems { get; init; } = [];
    public NativeUpgradeChain[] UpgradeChains { get; init; } = [];
    public NativeQuestDiagnostic[] QuestDiagnostics { get; init; } = [];
    public NativeCampaign? GovernorCampaign { get; init; }
    public NativeMaterialCount[] MaterialCounts { get; init; } = [];
    public NativeSavedMacro[] SavedMacros { get; init; } = [];

    public static NativeCitySnapshot From(Player player, World world, Func<WorldObject, (int Width, int Height)>? footprint = null, Func<WorldObject, NativeHarvestRule?>? harvest = null) => new(1, world.WorldName, player.Level,
        player.Gold, player.Cash, player.Energy, player.Goods, world.Population, world.PopulationCap,
        world.SizeX, world.SizeY,
        world.MapRects.OrderBy(r => r.X).ThenBy(r => r.Y).Select(r => new NativeRect(r.X,r.Y,r.Width,r.Height)).ToArray(),
        world.Objects.Where(o => !o.Deleted && o.StoredInId is null)
            .OrderBy(o => o.WorldFlatId)
            .Select(o =>
            {
                var size = footprint?.Invoke(o) ?? (0, 0);
                return new NativeObject(o.WorldFlatId,o.ItemName,o.ClassName.ToString(),o.State.ToDescriptionString(),
                    o.X,o.Y,o.Z ?? 0,o.Direction,
                    size.Item1 > 0 && size.Item2 > 0 ? size.Item1 : null,
                    size.Item1 > 0 && size.Item2 > 0 ? size.Item2 : null,
                    o.GetItemName(), o.ContractName, o.TargetBuildingName, o.Stage,
                    o.CurrentState is null ? null : (int)o.CurrentState.Value, o.FinishedBuilds, o.RequiredStages, o.StreakLength, o.EnergyModifier, o.ActivationTime, o.InactiveTime) { SignText=o.ItemName.StartsWith("citySign_2x12", StringComparison.Ordinal) ? o.CustomName : null, ParentMacroObjectId=o.ParentMacroObjectId, PlantTime=o.PlantTime, HarvestRule=harvest?.Invoke(o) };
            }).ToArray());
}

public sealed record NativeRect(int X,int Y,int Width,int Height);
public sealed record NativeObject(int Id,string ItemName,string ClassName,string State,int X,int Y,int Z,int Direction,int? FootprintWidth = null,int? FootprintHeight = null, string? EffectiveItemName = null,
    string? ContractName = null, string? TargetBuildingName = null, int? ConstructionStage = null,
    int? ConstructionState = null, int? FinishedBuilds = null, int? RequiredStages = null, int StreakLength = 0, int EnergyModifier = 0, long? ActivationTime = null, long? InactiveTime = null)
{
    public string? SignText { get; init; }
    public string? ParentMacroObjectId { get; init; }
    public double? PlantTime { get; init; }
    public NativeHarvestRule? HarvestRule { get; init; }
}
public sealed record NativeHarvestRule(double DurationMs,int? EnergyCost,int? BaseCoinYield);
public sealed record NativeSavedMacro(string Name,string ParentItemName,int[] ChildIds);


// Report only exact inventory keys referenced by direct gate metadata.
// This is a count of saved inventory, not a complete eligibility decision.
public sealed record NativeMaterialCount(string Name, long? Amount)
{
    public static NativeMaterialCount[] ForGates(IEnumerable<NativeVisualItem> items, IEnumerable<InventoryItem> inventory)
    {
        var names = items.SelectMany(i => i.Gates)
            .Where(g => string.IsNullOrEmpty(g.Type) || g.Type is "inventory" or "upgrade_inventory" ||
                (g.Type == "mechanic_inventory" && g.Data == "currentInventory"))
            .SelectMany(g => g.Keys).Select(k => k.Name)
            .OfType<string>().Where(n => !string.IsNullOrWhiteSpace(n))
            .ToHashSet(StringComparer.Ordinal);
        var groups = inventory.Where(i => i.StorageType is null && names.Contains(i.Name))
            .ToLookup(i => i.Name, StringComparer.Ordinal);
        return names.OrderBy(n => n, StringComparer.Ordinal).Select(n =>
        {
            var entries = groups[n];
            return new NativeMaterialCount(n, entries.Any(i => i.Amount < 0) ? null : entries.Sum(i => (long)i.Amount));
        }).ToArray();
    }
}
