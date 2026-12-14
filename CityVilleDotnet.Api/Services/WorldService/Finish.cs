using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

public sealed class Finish(CityVilleDbContext context) : AmfService<FinishRequest>
{
    public override async Task<ASObject> HandlePacket(FinishRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        if (request.Building?.Position is null)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.FranchiseLocation)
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
            .ThenInclude(x => x.MapRects)
            .Include(x => x.InventoryItems)
            .Include(x => x.Quests)
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.GlobalTableOverrides)
            .Include(x => x.Coupons)
            .Include(x => x.Flags.Where(f => f.Name == "completed_bridge" || f.Name == "show_energy_modifier"))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (player is null) throw new Exception("Player not found");

        var world = player.GetWorld();

        // A newly placed site can still be addressed by its client id. Never guess across collisions.
        var position = request.Building.Position;
        var id = request.Building.Id;
        var matches = world.Objects.Where(o => id > 0
            ? o.WorldFlatId == id || o.TempId == id
            : !o.Deleted && o.StoredInId is null && o.X == position.X && o.Y == position.Y && (o.Z ?? 0) == position.Z)
            .Take(2).ToArray();
        if (matches.Length != 1 || id < 0)
            return new CityVilleResponse().Error(GameErrorType.ForceReload);

        var obj = matches[0];
        if (obj.X != position.X || obj.Y != position.Y || (obj.Z ?? 0) != position.Z)
            return new CityVilleResponse().Error(GameErrorType.ForceReload);

        if (obj.Builds is null)
            return new CityVilleResponse().Error(GameErrorType.ForceReload);

        if (obj.Deleted || obj.StoredInId is not null || obj.ClassName != BuildingClassType.ConstructionSite || !obj.IsConstructionComplete())
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        if (string.IsNullOrEmpty(obj.TargetBuildingName) || GameSettingsManager.Instance.GetItem(obj.TargetBuildingName) is not { } targetItem)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);
        if (!player.CanConsumeInventoryGate(targetItem, "build"))
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        var constructionItemName = obj.ItemName;

        var createdObjects = obj.FinishConstruction();

        foreach (var newObject in createdObjects)
        {
            newObject.UpdateWorldFlatId(world.GetAvailableBuildingId());
            world.AddBuilding(newObject);
        }

        var finishedItem = GameSettingsManager.Instance.GetItem(obj.GetItemName());

        if (finishedItem is not null)
        {
            world.GrantFreeExpansions(finishedItem.GrantedExpansionsOnFinish, finishedItem.GrantedExpansionType);

            foreach (var consumed in player.ConsumeInventoryGate(finishedItem, "build"))
                context.Set<InventoryItem>().Remove(consumed);
        }

        player.RemoveObjectTableOverrides(obj.WorldFlatId);

        if (obj.GetClassName() == BuildingClassType.ZooEnclosure)
            obj.GrantInitialZooAnimal(player.Snuid);

        if (obj.GetClassName() == BuildingClassType.Bridge)
            player.CompleteBridge();

        if (obj.GetClassName() == BuildingClassType.PowerStation)
            player.SetFlag("show_energy_modifier", 1);

        world.CalculatePopulation();
        
        if(finishedItem?.Population?.Min is not null)
            player.HandleQuestsProgress("incrementalPopulationCount", amount: finishedItem.Population.Min.Value);

        player.HandleQuestsProgress(""); // Empty actionType to force recheck counts
        player.HandleQuestsProgress("finishConstructionByName", itemName: obj.GetItemName());
        player.HandleQuestsProgress("finishConstructionByKeyword", itemName: obj.GetItemName());
        player.HandleQuestsProgress("finishConstructionByClass", className: obj.GetClassName().ToString());

        player.CollectDoobersRewards(constructionItemName);

        if (finishedItem?.GetGameEventMechanic("finish")?.ClassName == "CityAtNightMechanic")
        {
            player.OpenCityAtNight(finishedItem.Name);
        }

        player.RefreshGlassFactoryObjectives();
        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse().MetaData(new ASObject { ["QuestComponent"] = AmfConverter.Convert(player.Quests.ToQuestComponent()) }).Data(new ASObject
        {
            ["id"] = obj.WorldFlatId
        });
    }
}

public class FinishRequest
{
    [AmfParam(1)] public BuildingFinishRequest Building { get; set; } = new();
}

public class BuildingFinishRequest
{
    [AmfParam("position")] public PerformActionPositionRequest Position { get; set; } = new();
    [AmfParam("id")] public int Id { get; set; }
}