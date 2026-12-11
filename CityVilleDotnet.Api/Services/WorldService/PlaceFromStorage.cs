using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

public class PlaceFromStorage(CityVilleDbContext context) : AmfService<PlaceFromStorageRequest>
{
    public override async Task<ASObject> HandlePacket(PlaceFromStorageRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.InventoryItems)
            .ThenInclude(x => x.StoredObject)
            .ThenInclude(x => x!.FranchiseLocation)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (player is null) throw new Exception("Player not found");
        if (request.Storage.Length == 0) throw new Exception("Invalid storage request");

        var storageRequest = request.Storage[0];
        var item = player.InventoryItems.FirstOrDefault(x => x.StorageType == storageRequest.Key && x.Name == request.Building.ItemName);

        if (item is null) throw new Exception("Item can't be found from inventory");

        // A stack without StoredObject is legitimate for classes explicitly stored as
        // quantities by SendToStorage. Do not consume it until reconstruction is possible.
        // Only static, unambiguous XML classes are supported by this candidate.
        var world = player.GetWorld();
        var gameItem = GameSettingsManager.Instance.GetItem(request.Building.ItemName);
        if (item.Amount <= 0)
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        WorldObject newBuilding;
        if (item.StoredObject is not null)
        {
            // Old saves can contain grouped copies of a stateful object. Never duplicate
            // the same snapshot or silently discard the remaining units in such a row.
            if (item.Amount != 1)
                return new CityVilleResponse().Error(GameErrorType.InvalidState);

            var snapshot = item.StoredObject;
            // Reattachment is deliberately limited to unlinked ordinary buildings.
            // Other legacy snapshots need a separate contract/identifier audit.
            if (snapshot.ClassName is not (BuildingClassType.Business or BuildingClassType.Residence) ||
                snapshot.Deleted || snapshot.StoredInId is not null ||
                snapshot.ParentMacroObjectId is not null || snapshot.IsMacroObjectCandidate ||
                snapshot.ItemOwner is not null || snapshot.FranchiseLocation is not null ||
                snapshot.GetItemName() != item.Name ||
                world.Objects.Any(o => o.Id == snapshot.Id))
                return new CityVilleResponse().Error(GameErrorType.InvalidState);

            newBuilding = snapshot;
            newBuilding.RestoreInventoryPosition(request.Building.Position.X, request.Building.Position.Y,
                request.Building.Position.Z, request.Building.Direction, world.GetAvailableBuildingId());
        }
        else
        {
            var expectedClass = gameItem?.Type switch
            {
                "decoration" => BuildingClassType.Decoration,
                "road" => BuildingClassType.Road,
                "sidewalk" => BuildingClassType.Sidewalk,
                "parking_lot" => BuildingClassType.ParkingLot,
                _ => (BuildingClassType?)null
            };
            // GetBuildingClassType has a Decoration fallback for unknown types.
            // Requiring both exact XML type and class avoids treating unknown items as decorations.
            if (gameItem is null || expectedClass is null || gameItem.Construction is not null ||
                gameItem.GetBuildingClassType() != expectedClass.Value || !expectedClass.Value.IsStackable())
                return new CityVilleResponse().Error(GameErrorType.InvalidState);

            var now = ServerUtils.GetCurrentTime();
            newBuilding = new WorldObject(item.Name, expectedClass.Value, null, false, -1,
                WorldObjectState.Static, request.Building.Direction, now, now,
                request.Building.Position.X, request.Building.Position.Y, request.Building.Position.Z,
                world.GetAvailableBuildingId());
        }

        world.AddBuilding(newBuilding);
        var inventoryItem = player.RemoveItem(request.Building.ItemName, 1, storageRequest.Key);

        if (inventoryItem is not null)
        {
            // The stored entity is now attached to the world. Delete only the inventory row.
            context.Remove(inventoryItem);
        }

        world.CalculatePopulation();

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class PlaceFromStorageRequest
{
    [AmfParam(1)] public BuildingPlaceFromStorageRequest Building { get; set; } = new();
    [AmfParam(3)] public StorageDetails[] Storage { get; set; } = [];
}

public class BuildingPlaceFromStorageRequest
{
    [AmfParam("position")] public PerformActionPositionRequest Position { get; set; } = new();
    [AmfParam("itemName")] public string ItemName { get; set; } = string.Empty;
    [AmfParam("direction")] public int Direction { get; set; }
}

public class PlaceFromStorageRequestValidator : AbstractValidator<PlaceFromStorageRequest>
{
    public PlaceFromStorageRequestValidator()
    {
        RuleFor(x => x.Building.ItemName).NotEmpty().MaximumLength(64);
    }
}