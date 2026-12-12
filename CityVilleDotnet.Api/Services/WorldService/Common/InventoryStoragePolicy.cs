using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.EnumExtensions;

namespace CityVilleDotnet.Api.Services.WorldService.Common;

// Shared symmetry guard: saving a quantity must not discard a stateful object
// or create a stack that PlaceFromStorage cannot restore.
internal static class InventoryStoragePolicy
{
    // SQL StorageType is limited to 64 characters. Preserve case and key
    // identity; do not normalize a valid legacy key.
    internal static bool HasValidKey(StorageDetails[]? storage) =>
        storage is { Length: > 0 } && storage[0] is { } first &&
        !string.IsNullOrWhiteSpace(first.Key) && first.Key.Length <= 64;

    internal static BuildingClassType? GetRestorableStaticClass(string itemName)
    {
        var item = GameSettingsManager.Instance.GetItem(itemName);
        var expected = item?.Type switch
        {
            "decoration" => BuildingClassType.Decoration,
            "road" => BuildingClassType.Road,
            "sidewalk" => BuildingClassType.Sidewalk,
            "parking_lot" => BuildingClassType.ParkingLot,
            _ => (BuildingClassType?)null
        };
        return item is not null && expected is not null &&
               item.Construction is null && item.GetBuildingClassType() == expected.Value &&
               expected.Value.IsStackable() ? expected : null;
    }

    internal static bool CanStoreAsStaticStack(WorldObject obj) =>
        GetRestorableStaticClass(obj.ItemName) == obj.ClassName &&
        obj.State == WorldObjectState.Static && !obj.Deleted &&
        obj.GetItemName() == obj.ItemName && obj.StoredInId is null &&
        obj.ParentMacroObjectId is null && !obj.IsMacroObjectCandidate &&
        obj.ItemOwner is null && obj.FranchiseLocation is null &&
        obj.CustomName is null && obj.UpgradeActionCount is null or 0 &&
        obj.HarvestEndTime is null && obj.MechanicCounters.Count == 0 &&
        obj.CrewMembers.Count == 0 && obj.StorageItems.Count == 0 &&
        obj.Slots.Count == 0 && obj.Workers.Count == 0 && obj.SupplyResources.Count == 0 &&
        obj.ContractName is null && obj.TargetBuildingName is null && obj.TargetBuildingClass is null &&
        obj.UpgradeItemName is null && obj.UpgradeActionCount2 is null or 0 &&
        obj.RemodelItemName is null && obj.RemodelBuilds is null or 0 &&
        !obj.GivenFreeItem && obj.ActivationTime is null && obj.InactiveTime is null &&
        obj.StreakLength == 0 && obj.EnergyModifier == 0;
}
