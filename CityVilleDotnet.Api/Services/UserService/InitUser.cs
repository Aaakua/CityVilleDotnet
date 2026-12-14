using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Api.Services.UserService;

internal sealed class InitUser(CityVilleDbContext context, ILogger<InitUser>? logger = null) : AmfService
{
    internal static bool CanResumeStarterLot(Player player)
    {
        if (!player.IsNew || !player.Quests.Any(q => q.Name == "q_rename_city" && q.QuestType == QuestType.Active))
            return false;

        var world = player.GetWorld();
        return world.Type == WorldType.Main && world.Objects.Any(o =>
            !o.Deleted && o.StoredInId is null && o.X == -11 && o.Y == 25 && (o.Z ?? 0) == 0 &&
            (o is { ClassName: BuildingClassType.Residence, ItemName: "res_cottage3" } or
                  { ClassName: BuildingClassType.ConstructionSite, TargetBuildingName: "res_cottage3" }));
    }

    public override async Task<ASObject> HandlePacket(object[] @params, Guid playerId, CancellationToken cancellationToken)
    {
        // The existing player update serializes simultaneous logins until inventory and flags are saved.
        await using var login = context.Database.CurrentTransaction is null && context.Database.IsSqlServer()
            ? await context.Database.BeginTransactionAsync(cancellationToken) : null;
        // Always start at the main world when loading the game
        // Also avoid an issue with bitmap size between worlds (GameWorld.as:2840)
        await context.Set<Player>()
            .Where(x => x.Id == playerId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastPlayedWorldType, WorldType.Main), cancellationToken);

        var hubNames = GameSettingsManager.Instance.GetPreyGroups().SelectMany(x => x.GetHubNames()).ToList();

        var preyPlayer = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.PreyGroups)
            .ThenInclude(x => x.Hunters)
            .Include(x => x.Worlds.Where(w => w.Type == WorldType.Main))
            .ThenInclude(x => x.Objects.Where(o => hubNames.Contains(o.ItemName)))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        preyPlayer.RefreshPreyGroups(preyPlayer.GetWorld(), ServerUtils.GetCurrentTimeSeconds());

        await context.SaveChangesAsync(cancellationToken);

        // Handle energy regeneration
        var trackedUser = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Quests)
            .Include(x => x.SeenFlags)
            .Include(x => x.InventoryItems)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (trackedUser is null)
            throw new Exception("Player not found for user");

        // Older registrations used the population of the map after the first build.
        // A temporary id identifies a client object, never permission to delete it.
        var starter = trackedUser.GetWorld();
        if (trackedUser.IsNew && starter.Type == WorldType.Main && starter.PopulationMin == 0 &&
            starter.Objects.Any(o => o.ItemName == "res_ritahouse" && !o.Deleted && o.StoredInId is null))
            starter.CalculatePopulation();

        trackedUser.UpdateEnergy();
        trackedUser.GetWorld().CleanTempIDs();
        trackedUser.SpawnEligibleQuests();
        trackedUser.RefreshGlassFactoryObjectives();
        // Re-evaluate recorded power objectives after loading the complete owned world.
        // Supply counters remain event-driven; this does not grant new supply or rewards.
        if (!trackedUser.IsNew)
        {
            trackedUser.RefreshPowerTimers();
            trackedUser.RefreshEnergyBonusObjectives();
            trackedUser.RefreshCitySignObjective();
            if (trackedUser.Level >= 20 && trackedUser.Quests.Any(q => q.QuestType == QuestType.Active &&
                q.Name is "q_mall_solar" or "qf_broadway_fantasm" or "q_keys_hillside"))
            {
                var worlds = context.Set<Player>().Where(p => p.Id == playerId).SelectMany(p => p.Worlds);
                var objects = await worlds.SelectMany(w => w.Objects)
                    .Select(o => new { o.ItemName, o.TargetBuildingName }).ToListAsync(cancellationToken);
                var owned = objects.SelectMany(o => new[] { o.ItemName, o.TargetBuildingName ?? "" }).ToHashSet();
                owned.UnionWith(await worlds.SelectMany(w => w.MacroObjects)
                    .Select(m => m.ParentItemName).ToListAsync(cancellationToken));
                var variants = ServiceProvider?.GetService<IConfiguration>()?.GetSection("experiments")
                    .Get<List<CityVilleDotnet.Api.Pages.Experiment>>()?.Where(e => e.Name == DistrictGrants.Broadway).ToArray();
                DistrictGrants.Apply(trackedUser, owned, variants?.Length == 1 ? variants[0].Variant : null);
            }
        }
        trackedUser.ResumeGovernorVampireFourth();
        

        await context.SaveChangesAsync(cancellationToken);

        if (login != null) await login.CommitAsync(cancellationToken);

        var user = await context.Set<Player>()
            .AsSplitQuery()
            .AsNoTracking()
            .Include(x => x.Quests.OrderBy(q => q.Order))
            .Include(x => x.InventoryItems)
            .ThenInclude(x => x.StoredObject)
            .ThenInclude(x => x!.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.MapRects)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.IncentivizedExpansions)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.MacroObjects)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.TrainOrder)
            .ThenInclude(x => x!.Workers)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.CrewMembers)
            .ThenInclude(x => x.Player)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.StorageItems)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.Slots)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.SupplyResources)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.Workers)
            .Include(x => x.SeenFlags)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.Flags)
            .Include(x => x.Coupons)
            .Include(x => x.Wishlist)
            .Include(x => x.Friends.Where(f => f.Status == FriendshipStatus.Accepted))
            .ThenInclude(x => x.FriendPlayer)
            .ThenInclude(x => x!.Worlds.Where(w => w.Type == WorldType.Main))
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Licenses)
            .Include(x => x.Cars)
            .Include(x => x.CraftingParts)
            .Include(x => x.RequestInventoryItems)
            .Include(x => x.Franchises)
            .ThenInclude(x => x.Locations)
            .Include(x => x.LotOrders) // FIXME: Limit orders
            .Include(x => x.VisitorHelpOrders) // FIXME: Limit orders
            .Include(x => x.Masteries)
            .Include(x => x.GlobalTableOverrides)
            .Include(x => x.PreyGroups)
            .ThenInclude(x => x.Captures)
            .Include(x => x.PreyGroups)
            .ThenInclude(x => x.Hunters)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (user is null)
            throw new Exception("Player not initialized correctly");

        // Rows only, the summaries of the non active worlds are built from the persisted fields
        var allWorlds = await context.Set<World>()
            .AsNoTracking()
            .Where(w => w.Player!.Id == user.Id)
            .ToListAsync(cancellationToken);

        logger?.LogInformation("InitUser state: IsNew={IsNew} FirstDay={FirstDay} Level={Level} Quests={QuestCount}",
            user.IsNew, user.FirstDay, user.Level, user.Quests.Count);
        var dto = user.ToDto(allWorlds);
        // On reconnect, let the player use the placed site or open the naming dialog.
        // Only the login presentation changes. The completion flag and reward still
        // belong to the normal tutorial and quest handlers.
        if (CanResumeStarterLot(user))
            dto.UserInfo.IsNew = false;

        var userObj = AmfConverter.Convert(dto);

        var quests = new ASObject();

        if (!dto.UserInfo.IsNew)
            quests["QuestComponent"] = AmfConverter.Convert(user.Quests.ToQuestComponent());

        if (userObj is null) throw new DomainException(GameErrorType.ForceReload, "Error while initializing user");

        return new CityVilleResponse().Data(userObj).MetaData(quests);
    }
}