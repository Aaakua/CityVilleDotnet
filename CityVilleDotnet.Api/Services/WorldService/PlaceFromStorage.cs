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
        var matches = player.InventoryItems.Where(x => x.StorageType == storageRequest.Key &&
            x.Name == request.Building.ItemName).OrderBy(x => x.Id).ToArray();
        if (matches.Length == 0) return new CityVilleResponse().Error(GameErrorType.InvalidState);

        var index = Math.Max(0, storageRequest.ItemIndex ?? 0);
        // The original vector is ordered by insertion; the same stable SQL row
        // order is used by ToStorageComponentDto. Never guess mixed/legacy snapshots.
        var snapshots = matches.All(x => x.StoredObject is not null && x.Amount == 1);
        var stack = matches.All(x => x.StoredObject is null && x.Amount > 0);
        if ((!snapshots && !stack) || (snapshots && index >= matches.Length) ||
            (snapshots && matches.Length > 1 && storageRequest.ItemIndex is null))
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        var item = snapshots ? matches[index] : matches[0];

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
        // Remove the selected row, not the first row sharing the same name.
        item.RemoveAmount(1);
        if (item.Amount == 0)
        {
            player.InventoryItems.Remove(item);
            context.Remove(item);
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