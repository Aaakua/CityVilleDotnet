using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

public class SendToStorage(CityVilleDbContext context) : AmfService<SendToStorageRequest>
{
    public override async Task<ASObject> HandlePacket(SendToStorageRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        if (!InventoryStoragePolicy.HasValidKey(request.Storage))
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.FranchiseLocation)
            .Include(x => x.InventoryItems)
            .ThenInclude(x => x.StoredObject)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (player is null) throw new Exception("Player not found");

        var world = player.GetWorld();
        var obj = world.GetBuildingByCoord(request.Building.Position.X, request.Building.Position.Y, request.Building.Position.Z);

        if (obj is null || obj.Deleted || obj.ClassName == BuildingClassType.ConstructionSite)
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        // Validate before mutating the inventory or removing the map entity.
        if (world.Objects.Any(o => o.StoredInId == obj.WorldFlatId) ||
            await context.Set<InventoryItem>().AnyAsync(i => i.StoredObject != null &&
                i.StoredObject.Id == obj.Id, cancellationToken))
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        var storageRequest = request.Storage[0];
        var isStackable = obj.GetClassName().IsStackable();

        var matches = player.InventoryItems.Where(i => i.Name == obj.GetItemName() &&
            i.StorageType == storageRequest.Key).ToArray();
        if (isStackable)
        {
            // Load dependents only for the selected object, not for the whole city.
            // A quantity stack cannot represent these persisted relationships.
            var entry = context.Entry(obj);
            await entry.Collection(o => o.CrewMembers).LoadAsync(cancellationToken);
            await entry.Collection(o => o.StorageItems).LoadAsync(cancellationToken);
            await entry.Collection(o => o.Slots).LoadAsync(cancellationToken);
            await entry.Collection(o => o.Workers).LoadAsync(cancellationToken);
            await entry.Collection(o => o.SupplyResources).LoadAsync(cancellationToken);
            // Never destroy an object that this server cannot reconstruct as a static stack.
            if (!InventoryStoragePolicy.CanStoreAsStaticStack(obj))
                return new CityVilleResponse().Error(GameErrorType.InvalidState);

            if (matches.Any(i => i.StoredObject is not null || i.Amount <= 0) ||
                matches.Sum(i => (long)i.Amount) >= int.MaxValue)
                return new CityVilleResponse().Error(GameErrorType.InvalidState);
            player.AddItem(obj.GetItemName(), 1, storageRequest.Key);
        }
        else
        {
            // Only ordinary unlinked buildings have a tested restore path.
            if (obj.ClassName is not (BuildingClassType.Business or BuildingClassType.Residence) ||
                obj.Deleted || obj.StoredInId is not null || obj.ParentMacroObjectId is not null ||
                obj.IsMacroObjectCandidate || obj.ItemOwner is not null ||
                obj.FranchiseLocation is not null ||
                matches.Any(i => i.StoredObject is null || i.Amount != 1))
                return new CityVilleResponse().Error(GameErrorType.InvalidState);
            // One SQL row per physical object. AMF still groups by item name.
            player.InventoryItems.Add(new InventoryItem(obj.GetItemName(), 1, storageRequest.Key, obj));
        }

        world.RemoveBuilding(obj);

        if (isStackable)
            context.Remove(obj);
        
        player.HandleQuestsProgress("storeItemByClass", className: storageRequest.Key);
        
        world.CalculatePopulation();

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class SendToStorageRequest
{
    [AmfParam(1)] public BuildingSendToStorageRequest Building { get; set; } = new();
    [AmfParam(3)] public StorageDetails[] Storage { get; set; } = [];
}

public class BuildingSendToStorageRequest
{
    [AmfParam("position")] public PerformActionPositionRequest Position { get; set; } = new();
}