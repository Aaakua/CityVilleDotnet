using CityVilleDotnet.Api.Data;
using CityVilleDotnet.Api.Pages;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Test.Integration;

public sealed class NativeCitySnapshotTests
{
    [Fact]
    public void SnapshotDoesNotChangeSavedObjectsOrExposeDeletedObjects()
    {
        var player = new Player();
        var live = new WorldObject("road", default, null, false, -1, default, 1, null, null, 4, 8, 0, 9);
        var deleted = new WorldObject("removed", default, null, true, -1, default, 0, null, null, 2, 1, 0, 10);
        var stored = new WorldObject("stored", default, null, false, -1, default, 0, null, null, 7, 7, 0, 11);
        stored.StoreIn(9,0);
        var world = new World("test",36,36,30,0,30,100,30,
            [new MapRect { X = -2, Y = 3, Width = 8, Height = 8 }], [live,deleted,stored]);
        var snapshot = NativeCitySnapshot.From(player, world);
        Assert.Equal(1,snapshot.Version);
        Assert.Equal("test",snapshot.CityName);
        Assert.Equal(30,snapshot.Population);
        Assert.Equal(3,world.Objects.Count);
        Assert.Equal(9,stored.StoredInId);
        var item = Assert.Single(snapshot.Objects);
        Assert.Equal(9,item.Id);
        Assert.Equal(4,item.X);
        Assert.Equal(8,item.Y);
        Assert.Equal(1,item.Direction);
        Assert.Equal(-2,Assert.Single(snapshot.Rects).X);
        Assert.True(deleted.Deleted);
    }

    [Fact]
    public void FootprintResolverOnlyReceivesVisibleObjectsAndPreservesUnknown()
    {
        var player = new Player();
        var known = new WorldObject("road", default, null, false, -1, default, 1, null, null, 4, 8, 0, 9);
        var unknown = new WorldObject("unknown", default, null, false, -1, default, 0, null, null, 2, 1, 0, 10);
        var hidden = new WorldObject("stored", default, null, false, -1, default, 0, null, null, 7, 7, 0, 11);
        hidden.StoreIn(9,0);
        var world = new World("test",36,36,30,0,30,100,30,[],[known,unknown,hidden]);
        var calls = new List<string>();
        var snapshot = NativeCitySnapshot.From(player, world, o =>
        {
            calls.Add(o.ItemName);
            return o.ItemName == "road" ? (3,2) : (0,0);
        });
        Assert.Equal(new[]{"road","unknown"},calls);
        Assert.Equal(3,snapshot.Objects[0].FootprintWidth);
        Assert.Equal(2,snapshot.Objects[0].FootprintHeight);
        Assert.Null(snapshot.Objects[1].FootprintWidth);
        Assert.Null(snapshot.Objects[1].FootprintHeight);
        Assert.Equal(1,known.Direction);
    }

    [Fact]
    public void SnapshotRetainsContractEffectiveNameAndWireStateWithoutMutatingObject()
    {
        var player = new Player();
        var plot = new WorldObject("plot", default, "crop_wheat", false, -1, WorldObjectState.OpenHarvestable, 1, null, null, 4, 8, 0, 9);
        var world = new World("test",36,36,30,0,30,100,30,[],[plot]);
        var snapshot = NativeCitySnapshot.From(player, world);
        var item=Assert.Single(snapshot.Objects);
        Assert.Equal("plot",item.ItemName);
        Assert.Equal("crop_wheat",item.EffectiveItemName);
        Assert.Equal("crop_wheat",item.ContractName);
        Assert.Equal("openHarvestable",item.State);
        Assert.Null(item.TargetBuildingName);
        Assert.Equal(WorldObjectState.OpenHarvestable,plot.State);
    }

    [Fact]
    public void SnapshotPreservesConstructionCountersWithoutAdvancingTheSite()
    {
        var player=new Player();
        var site=new WorldObject("example_power_station",BuildingClassType.Municipal,null,false,-1,WorldObjectState.Static,0,null,null,4,8,0,9);
        site.SetAsConstructionSite("example_construction",5);
        site.AddConstructionStage();
        var world=new World("test",36,36,30,0,30,100,30,[],[site]);
        var obj=Assert.Single(NativeCitySnapshot.From(player,world).Objects);
        Assert.Equal("example_power_station",obj.TargetBuildingName);
        Assert.Equal(1,obj.FinishedBuilds);
        Assert.Equal(5,obj.RequiredStages);
        Assert.Equal(1,site.Stage);
        Assert.Equal(1,site.Builds);
    }

    [Fact]
    public void SnapshotPreservesStoredPowerStreakWithoutRecomputingTime()
    {
        var station=new WorldObject("test_power_station",BuildingClassType.PowerStation,null,false,-1,WorldObjectState.Static,0,null,null,1,1,0,1);
        station.Supply(0,[5],0);
        var world=new World("test",36,36,30,0,30,100,30,[],[station]);
        var item=Assert.Single(NativeCitySnapshot.From(new Player(),world).Objects);
        Assert.Equal(1,item.StreakLength);
        Assert.Equal(5,item.EnergyModifier);
        Assert.Equal(station.ActivationTime,item.ActivationTime);
        Assert.Null(item.InactiveTime);
        Assert.Equal(5,station.EnergyModifier);
    }

    [Fact]
    public void MaterialCountsIncludeOnlyRelevantUnstoredInventoryAndZeroForMissingKeys()
    {
        var item=new NativeVisualItem("station",null,null,null,[])
        {
            Gates=[
                new NativeGate("build","composite",null,[new NativeGateKey("materials","1",null,null,null)]),
                new NativeGate("materials","inventory",null,[new NativeGateKey("wood","12",null,null,null),new NativeGateKey("glass","4",null,null,null)]),
                new NativeGate("crew","crew",null,[new NativeGateKey("staff","4",null,null,null)]),
                new NativeGate("upgrade","mechanic_inventory","currentInventory",[new NativeGateKey("wood","5",null,null,null)])
            ]
        };
        InventoryItem[] inventory=[new("wood",3),new("wood",4),new("wood",99,"warehouse"),new("staff",4),new("unrelated",7)];
        var counts=NativeMaterialCount.ForGates([item],inventory);
        Assert.Equal(new[]{new NativeMaterialCount("glass",0),new NativeMaterialCount("wood",7)},counts);
        Assert.Equal(99,inventory[2].Amount);
    }
    [Fact]
    public void CorruptNegativeCountsRemainUnknownRatherThanAvailable()
    {
        var item=new NativeVisualItem("station",null,null,null,[])
        {
            Gates=[new NativeGate("build",null,null,[new NativeGateKey("wood","12",null,null,null)])]
        };
        Assert.Equal(new NativeMaterialCount("wood",null),Assert.Single(NativeMaterialCount.ForGates([item],[new InventoryItem("wood",10),new InventoryItem("wood",-1)])));
    }

    [Fact]
    public void SnapshotPreservesTimedHarvestMetadataWithoutAdvancingSavedClock()
    {
        var park=new WorldObject("mun_national_park_hq_4",BuildingClassType.Municipal,null,false,-1,WorldObjectState.Planted,1,null,1234567890.0,4,8,0,9);
        var world=new World("test",36,36,30,0,30,100,30,[],[park]);
        var rule=new NativeHarvestRule(999.999999504,3,100);
        var obj=Assert.Single(NativeCitySnapshot.From(new Player(),world,harvest:_=>rule).Objects);
        Assert.Equal(park.PlantTime,obj.PlantTime);
        Assert.Equal(rule,obj.HarvestRule);
        Assert.Equal(WorldObjectState.Planted,park.State);
        Assert.Equal(1234567890.0,park.PlantTime);
        Assert.Null(Assert.Single(NativeCitySnapshot.From(new Player(),world).Objects).HarvestRule);
    }
}
