using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Domain.Entities;
using FluorineFx;
using System.Globalization;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

// Both transform RPCs must validate before charging materials or modifying the world.
internal static class ExplodePreflight
{
    internal static bool TryPrepare(World world, WorldObject owner, WorldRectItem rect, ASObject? rawIds,
        out Dictionary<string,int> ids)
    {
        ids=new(StringComparer.Ordinal);
        if(rawIds is null || owner.Deleted || owner.StoredInId is not null ||
            world.Objects.Any(o=>o.StoredInId==owner.WorldFlatId))return false;
        if (world.NextBuildingId < 0) return false;
        var children=rect.Objects.Objects;
        var declared=new HashSet<string>(StringComparer.Ordinal);
        foreach(var child in children)
        {
            if(string.IsNullOrWhiteSpace(child.Id)||!declared.Add(child.Id)||
               (long)owner.X+child.X is < int.MinValue or > int.MaxValue||
               (long)owner.Y+child.Y is < int.MinValue or > int.MaxValue)return false;
            var item=GameSettingsManager.Instance.GetItem(child.ItemName);
            if(item is null)return false;
            if(child.UseConstructionSite=="true"&&item.Construction is not null&&
               GameSettingsManager.Instance.GetItem(item.Construction)?.NumberOfStages is not >=0)return false;
        }
        if(declared.Count==0 || (long)world.NextBuildingId+declared.Count>int.MaxValue)return false;
        // A new child must not shadow another existing object's temporary or flat ID.
        // The owner is being removed; preserve the original -1 sentinel.
        var occupied = new HashSet<int>(world.Objects.Where(o => o != owner)
            .SelectMany(o => new[] { o.WorldFlatId, o.TempId }));
        // Reserve the permanent IDs in the exact order World.Explode allocates them.
        // A client's temporary ID may equal its own new permanent ID, not a sibling's.
        var future=children.Select((child,index)=>(Key:child.Id,Flat:world.NextBuildingId+index))
            .ToDictionary(x=>x.Key,x=>x.Flat,StringComparer.Ordinal);
        var reserved=future.Values.ToHashSet();
        if(reserved.Overlaps(occupied))return false;
        var used=new HashSet<int>();
        foreach(var pair in rawIds)
        {
            if(pair.Value is null || pair.Value is bool ||
               !int.TryParse(Convert.ToString(pair.Value,CultureInfo.InvariantCulture),
                    NumberStyles.Integer,CultureInfo.InvariantCulture,out var id))return false;
            // Missing client IDs are supported by the original server (-1).
            // Validate uniqueness only for actual mapped children, not metadata.
            if(declared.Contains(pair.Key)&&id!=-1&&(id<0||occupied.Contains(id)||!used.Add(id)||
                (reserved.Contains(id)&&future[pair.Key]!=id)))return false;
            ids.Add(pair.Key,id);
        }
        return true;
    }
}
