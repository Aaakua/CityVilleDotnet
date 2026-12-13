using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.GlobalTableOverride;
using CityVilleDotnet.Factory.MapRect;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class FinishTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private WorldObject CreateBridgeConstructionSite(int x, int y)
    {
        var building = Faker.WorldObject(itemName: "test_bridge_expansion", className: BuildingClassType.Bridge, x: x, y: y);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.AddConstructionStage();
        building.AddConstructionStage();

        return building;
    }

    private static FinishRequest CreateFinishRequest(int x, int y)
    {
        return new FinishRequest
        {
            Building = new BuildingFinishRequest
            {
                Position = new PerformActionPositionRequest { X = x, Y = y, Z = 0 }
            }
        };
    }

    [Fact]
    public async Task Finish_BridgeWithGrantedExpansions_AddsMapRect()
    {
        var building = CreateBridgeConstructionSite(10, 20);
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);
        var request = CreateFinishRequest(10, 20);

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var mapRect = await Context.Set<MapRect>().FirstOrDefaultAsync(m => m.X == -12 && m.Y == -48, TestContext.Current.CancellationToken);

        mapRect.Should().NotBeNull();
        mapRect.Width.Should().Be(12);
        mapRect.Height.Should().Be(12);

        var updatedObj = await Context.Set<WorldObject>().FirstAsync(o => o.Id == building.Id, TestContext.Current.CancellationToken);

        updatedObj.ItemName.Should().Be("test_bridge_expansion");
    }

    [Fact]
    public async Task Finish_BridgeWithGrantedExpansions_IntersectingTerritory_DoesNotAddMapRect()
    {
        var existingRect = Faker.MapRect(x: -6, y: -42, width: 12, height: 12);
        var building = CreateBridgeConstructionSite(10, 20);
        var world = Faker.World(mapRects: [existingRect], objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);
        var request = CreateFinishRequest(10, 20);

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var mapRects = await Context.Set<MapRect>().ToListAsync(TestContext.Current.CancellationToken);

        mapRects.Should().HaveCount(1);
        mapRects[0].X.Should().Be(-6);
        mapRects[0].Y.Should().Be(-42);
    }

    [Fact]
    public async Task Finish_InventoryBuildGate_ConsumesGateItems()
    {
        var building = Faker.WorldObject(itemName: "test_gated_building", className: BuildingClassType.Municipal, x: 10, y: 20);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.AddConstructionStage();
        building.AddConstructionStage();
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);
        user.AddItem("test_gate_material", 2);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);
        var request = CreateFinishRequest(10, 20);

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().Include(x => x.InventoryItems).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.HasItem("test_gate_material").Should().BeFalse();
    }

    [Fact]
    public async Task Finish_ItemWithoutGrantedExpansions_DoesNotAddMapRect()
    {
        var building = Faker.WorldObject(itemName: "res_cottage3", className: BuildingClassType.Residence, x: 10, y: 20);
        building.SetAsConstructionSite("construction_3x3_4stage", 4);

        for (var stage = 0; stage < 4; stage++)
            building.AddConstructionStage();

        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);
        var request = CreateFinishRequest(10, 20);

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var mapRects = await Context.Set<MapRect>().ToListAsync(TestContext.Current.CancellationToken);

        mapRects.Should().BeEmpty();
    }

    [Fact]
    public async Task Finish_Corporation_StartsHarvestEndTimer()
    {
        var startTime = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        ServerUtils.TimeProvider = new FakeTimeProvider(startTime);
        var building = Faker.WorldObject(itemName: "test_corporation", className: BuildingClassType.Corporation, x: 10, y: 20);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.AddConstructionStage();
        building.AddConstructionStage();
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);

        var response = await handler.HandlePacket(CreateFinishRequest(10, 20), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        building.ItemName.Should().Be("test_corporation");
        building.HarvestEndTime.Should().Be(startTime.UtcDateTime.AddSeconds(600));
    }

    [Fact]
    public async Task Finish_Bridge_SetsCompletedBridgeFlag()
    {
        var building = CreateBridgeConstructionSite(10, 20);
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);

        var response = await handler.HandlePacket(CreateFinishRequest(10, 20), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().Include(x => x.Flags).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Flags.Should().ContainSingle(x => x.Name == "completed_bridge" && x.Value == 1);
    }

    [Fact]
    public async Task Finish_NotABridge_DoesNotSetCompletedBridgeFlag()
    {
        var building = Faker.WorldObject(itemName: "test_corporation", className: BuildingClassType.Corporation, x: 10, y: 20);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.AddConstructionStage();
        building.AddConstructionStage();
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);

        var response = await handler.HandlePacket(CreateFinishRequest(10, 20), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().Include(x => x.Flags).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Flags.Should().BeEmpty();
    }

    // test_drawbridge_construction rolls test_bridge_coupon_table: a not_spawnable coupon at 100%
    [Fact]
    public async Task Finish_DrawbridgeSite_BuildsDrawbridgeAndGivesCoupon()
    {
        var world = Faker.World();
        world.AddDrawbridgeSite();
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);

        var response = await handler.HandlePacket(CreateFinishRequest(56, -93), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();

        var player = await Context.Set<Player>().Include(x => x.Coupons).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.HasCoupon("test_bridge_coupon").Should().BeTrue();

        var drawbridge = await Context.Set<WorldObject>().FirstAsync(o => o.X == 56 && o.Y == -93 && EF.Property<int?>(o, "WorldId") == world.Id, TestContext.Current.CancellationToken);
        drawbridge.ItemName.Should().Be("mun_drawbridge");
    }

    [Fact]
    public async Task Finish_ConstructionWithBuildTables_RemovesOnlyTablesOfTheSite()
    {
        var building = Faker.WorldObject(itemName: "test_build_table_bus", className: BuildingClassType.Municipal, x: 10, y: 20, worldFlatId: 7);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.AddConstructionStage();
        building.AddConstructionStage();
        var user = Faker.Player(world: Faker.World(objects: [building]));
        user.AddItem("test_gate_material", 2);
        user.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "7"));
        user.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "8"));
        user.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "qm_test_global_table"));

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);

        var response = await handler.HandlePacket(CreateFinishRequest(10, 20), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var overrides = await GetOverrides(user.Id);

        overrides.Select(x => x.Source).Should().BeEquivalentTo(new[] { "8", "qm_test_global_table" });
    }

    [Fact]
    public async Task Finish_ConstructionNotComplete_KeepsBuildTables()
    {
        var building = Faker.WorldObject(itemName: "test_build_table_bus", className: BuildingClassType.Municipal, x: 10, y: 20, worldFlatId: 7);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.AddConstructionStage();
        var user = Faker.Player(world: Faker.World(objects: [building]));
        user.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "7"));

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);

        var response = await handler.HandlePacket(CreateFinishRequest(10, 20), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be((int)GameErrorType.InvalidState);
        (await GetOverrides(user.Id)).Should().ContainSingle(x => x.Source == "7");
    }

    private async Task<List<GlobalTableOverride>> GetOverrides(Guid playerId)
    {
        Context.ChangeTracker.Clear();

        return await Context.Set<Player>()
            .Where(x => x.Id == playerId)
            .SelectMany(x => x.GlobalTableOverrides)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Finish_PowerStationActivatesEnergyModifierFlagOnce()
    {
        var site=Faker.WorldObject(itemName:"test_power_station",className:BuildingClassType.PowerStation,x:10,y:20);
        site.SetAsConstructionSite("construction_3x3_2stage",2);
        site.AddConstructionStage();site.AddConstructionStage();
        var user=Faker.Player(world:Faker.World(objects:[site]));
        user.SetFlag("show_energy_modifier",0);
        await Context.AddAsync(user,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var response=await new Finish(Context).HandlePacket(CreateFinishRequest(10,20),user.Id,TestContext.Current.CancellationToken);
        Assert.Equal(0,Convert.ToInt32(response["errorType"]));
        Context.ChangeTracker.Clear();
        var player=await Context.Set<Player>().Include(x=>x.Flags).FirstAsync(x=>x.Id==user.Id,TestContext.Current.CancellationToken);
        Assert.Equal(1,Assert.Single(player.Flags,f=>f.Name=="show_energy_modifier").Value);
    }

    [Fact]
    public void EnergyModifiersExcludeStoredAndDeletedObjects()
    {
        var active=new WorldObject("test_power_station",BuildingClassType.PowerStation,null,false,-1,WorldObjectState.Static,0,null,null,1,1,0,1);
        var stored=new WorldObject("test_power_station",BuildingClassType.PowerStation,null,false,-1,WorldObjectState.Static,0,null,null,3,3,0,2);
        var deleted=new WorldObject("test_power_station",BuildingClassType.PowerStation,null,true,-1,WorldObjectState.Static,0,null,null,5,5,0,3);
        active.Supply(0,[5],0);stored.Supply(0,[8],0);deleted.Supply(0,[10],0);stored.StoreIn(1,0);
        var user=Faker.Player(world:Faker.World(objects:[active,stored,deleted]));
        Assert.Equal(5,user.GetEnergyModifierTotal());
    }

    [Fact]
    public async Task Finish_MissingMaterialsKeepsTheConstructionSiteAndEnergy()
    {
        var site=Faker.WorldObject(itemName:"test_gated_building",className:BuildingClassType.Municipal,x:10,y:20);
        site.SetAsConstructionSite("construction_3x3_2stage",2);
        site.AddConstructionStage();site.AddConstructionStage();
        var user=Faker.Player(world:Faker.World(objects:[site]));
        await Context.AddAsync(user,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var energy=user.Energy;var gold=user.Gold;
        var response=await new Finish(Context).HandlePacket(CreateFinishRequest(10,20),user.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)GameErrorType.InvalidState,Convert.ToInt32(response["errorType"]));
        Assert.Equal(BuildingClassType.ConstructionSite,site.ClassName);
        Assert.Equal("test_gated_building",site.TargetBuildingName);
        Assert.Equal(2,site.FinishedBuilds);
        Assert.Equal(energy,user.Energy);Assert.Equal(gold,user.Gold);
    }

    [Fact]
    public async Task Finish_MissingCoordinatesReturnsReloadWithoutConsumingInventory()
    {
        var user=Faker.Player(world:Faker.World());
        user.AddItem("test_gate_material",2);
        await Context.AddAsync(user,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var result=await new Finish(Context).HandlePacket(CreateFinishRequest(100,200),user.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)GameErrorType.ForceReload,Convert.ToInt32(result["errorType"]));
        var saved=await Context.Set<Player>().Include(p=>p.InventoryItems).SingleAsync(p=>p.Id==user.Id,TestContext.Current.CancellationToken);
        Assert.Equal(2,saved.CountInventoryItem("test_gate_material"));
    }

    [Fact]
    public async Task Finish_StaleIdAtReusedCoordinatesDoesNotConsumeMaterials()
    {
        var site=Faker.WorldObject(itemName:"test_gated_building",className:BuildingClassType.Municipal,x:10,y:20,worldFlatId:5);
        site.SetAsConstructionSite("construction_3x3_2stage",2);
        site.AddConstructionStage();site.AddConstructionStage();
        var user=Faker.Player(world:Faker.World(objects:[site]));
        user.AddItem("test_gate_material",2);
        await Context.AddAsync(user,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var request=CreateFinishRequest(10,20);request.Building.Id=99;
        var result=await new Finish(Context).HandlePacket(request,user.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)GameErrorType.ForceReload,Convert.ToInt32(result["errorType"]));
        var saved=await Context.Set<Player>().Include(p=>p.InventoryItems).Include(p=>p.Worlds).ThenInclude(w=>w.Objects)
            .SingleAsync(p=>p.Id==user.Id,TestContext.Current.CancellationToken);
        Assert.Equal(2,saved.CountInventoryItem("test_gate_material"));
        Assert.Equal(BuildingClassType.ConstructionSite,Assert.Single(saved.GetWorld().Objects).ClassName);
    }

    [Fact]
    public async Task Finish_ValidTemporaryClientIdRemainsCompatible()
    {
        var site=Faker.WorldObject(itemName:"test_gated_building",className:BuildingClassType.Municipal,x:10,y:20,worldFlatId:5,tempId:16777220);
        site.SetAsConstructionSite("construction_3x3_2stage",2);
        site.AddConstructionStage();site.AddConstructionStage();
        var user=Faker.Player(world:Faker.World(objects:[site]));user.AddItem("test_gate_material",2);
        await Context.AddAsync(user,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var request=CreateFinishRequest(10,20);request.Building.Id=16777220;
        var result=await new Finish(Context).HandlePacket(request,user.Id,TestContext.Current.CancellationToken);
        Assert.Equal(0,Convert.ToInt32(result["errorType"]));
        Context.ChangeTracker.Clear();
        var saved=await Context.Set<Player>().Include(p=>p.InventoryItems).Include(p=>p.Worlds).ThenInclude(w=>w.Objects)
            .SingleAsync(p=>p.Id==user.Id,TestContext.Current.CancellationToken);
        Assert.Equal(0,saved.CountInventoryItem("test_gate_material"));
        Assert.Equal("test_gated_building",Assert.Single(saved.GetWorld().Objects).ItemName);
    }
}
