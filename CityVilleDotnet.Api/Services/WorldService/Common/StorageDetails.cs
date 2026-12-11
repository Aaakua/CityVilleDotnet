using CityVilleDotnet.Api.Common.Amf;

namespace CityVilleDotnet.Api.Services.WorldService.Common;

public class StorageDetails
{
    [AmfParam("storageKey")] public string Key { get; set; } = string.Empty;
    // GMPlaceFromStorage.completeObjectDrop supplies the index in the item's vector.
    [AmfParam("itemIndex")] public int? ItemIndex { get; set; }
}