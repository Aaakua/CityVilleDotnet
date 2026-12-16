using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.GlobalTableOverride;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.WorldService;

// test_bus_upgradable requires level 2 and 5 upgrade actions, then becomes test_bus_upgradable_2 (commodityReq 20) and gives 100 coins
// onUpgrade: resetUpgradeActionCount, visits = maxVisits, closeBusiness + makeHarvestable
[Collection("Database")]
public class UpgradeBuildingTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Theory]
    [InlineData("mun_townhall", 499, 6, 0, "mun_townhall")]
    [InlineData("mun_townhall", 500, 5, 0, "mun_townhall")]
    [InlineData("mun_townhall", 500, 6, 0, "mun_townhall_2")]
    [InlineData("mun_townhall_2", 2000, 10, 4, "mun_townhall_2")]
    [InlineData("mun_townhall_2", 1999, 10, 5, "mun_townhall_2")]
    [InlineData("mun_townhall_2", 2000, 9, 5, "mun_townhall_2")]
    [InlineData("mun_townhall_2", 2000, 10, 5, "mun_townhall_3")]
    [InlineData("mun_townhall_3", 2000, 10, 5, "mun_townhall_3")]
    public async Task TownHall_UsesStaffAndPopulationWithoutChargingCash(
        string name, int population, int staff, int actions, string expected)
    {
        var ct = TestContext.Current.CancellationToken;
        var hall = Faker.WorldObject(itemName: name, className: BuildingClassType.Municipal,
            state: WorldObjectState.Planted, x: 1, y: 2, worldFlatId: 63);
        for (int i = 0; i < staff; i++) hall.AddCrewMember(null);
        hall.SetUpgradeAction(actions);
        var player = Faker.Player(world: Faker.World(population: population, objects: [hall]));
        player.SetCash(105);
        Context.Add(player);
        await Context.SaveChangesAsync(ct);
        Context.ChangeTracker.Clear();
        var result = await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(1, 2), player.Id, ct);
        Assert.Equal(name == expected ? (int)GameErrorType.InvalidState : 0, result["errorType"]);
        Context.ChangeTracker.Clear();
        var stored = await Context.Set<WorldObject>().Include(x => x.CrewMembers).SingleAsync(x => x.Id == hall.Id, ct);
        Assert.Equal(expected, stored.ItemName);
        Assert.Equal(staff, stored.CrewMembers.Count);
        Assert.Equal(105, (await Context.Set<Player>().SingleAsync(x => x.Id == player.Id, ct)).Cash);
    }

    [Fact]
    public async Task AcceptedFriend_IsPresentInBothNeighborAndInviteListsAfterReload()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = Faker.Player();
        var friend = Faker.Player();
        var pending = Faker.Player();
        user.SendFriendRequest(friend);
        user.SendFriendRequest(pending);
        Context.AddRange(user, friend, pending);
        await Context.SaveChangesAsync(ct);
        Context.ChangeTracker.Clear();
        var http = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        http.Request.Scheme = "http";
        http.Request.Host = new Microsoft.AspNetCore.Http.HostString("localhost");
        var mfs = new CityVilleDotnet.Api.Services.UserService.GetMFSData(Context,
            new Microsoft.AspNetCore.Http.HttpContextAccessor { HttpContext = http });
        async Task<List<object?>> Invitations(Guid id)
        {
            var result = await mfs.HandlePacket(Array.Empty<object>(), id, ct);
            return (List<object?>)((FluorineFx.ASObject)result["data"])["appFriends"];
        }
        Assert.Empty(await Invitations(user.Id));
        var links = await Context.Set<Friend>().Where(f => f.Player!.Id == friend.Id || f.FriendPlayer!.Id == friend.Id).ToListAsync(ct);
        Assert.Equal(2, links.Count);
        foreach (var link in links) link.Status = FriendshipStatus.Accepted;
        await Context.SaveChangesAsync(ct);
        Context.ChangeTracker.Clear();
        foreach (var (owner, other) in new[] { (user, friend), (friend, user) })
        {
            var contact = Assert.IsType<FluorineFx.ASObject>(Assert.Single(await Invitations(owner.Id)));
            Assert.Equal(other.Snuid, contact["zid"]);
            Assert.Equal(other.Username, contact["name"]);
            var init = new CityVilleDotnet.Api.Services.UserService.InitNeighbors(Context);
            var result = await init.HandlePacket(Array.Empty<object>(), owner.Id, ct);
            var neighbors = (List<object?>)((FluorineFx.ASObject)result["data"])["neighbors"];
            Assert.Equal(2, neighbors.Count);
            Assert.Contains(neighbors, row => Equals(((FluorineFx.ASObject)row!)["uid"], contact["uid"]));
        }
    }

    private static UpgradeBuildingRequest CreateUpgradeBuildingRequest(int x, int y)
    {
        return new UpgradeBuildingRequest
        {
            Building = new BuildingUpgradeBuildingRequest
            {
                Position = new PerformActionPositionRequest { X = x, Y = y, Z = 0 }
            }
        };
    }

    [Fact]
    public async Task UpgradeBuilding_RequirementsMet_UpgradesBusinessReadyToHarvest()
    {
        var business = Faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed, x: 10, y: 10);
        business.SetUpgradeAction(5);
        var world = Faker.World(objects: [business]);
        var player = Faker.Player(world: world);
        player.SetLevel(2);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var goldBefore = player.Gold;
        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var updatedBusiness = await Context.Set<WorldObject>().FirstAsync(x => x.Id == business.Id, TestContext.Current.CancellationToken);

        updatedBusiness.ItemName.Should().Be("test_bus_upgradable_2");
        updatedBusiness.State.Should().Be(WorldObjectState.ClosedHarvestable);
        updatedBusiness.Visits.Should().Be(20);
        updatedBusiness.UpgradeActionCount.Should().Be(0);
        updatedBusiness.CanHarvest().Should().BeTrue();
        player.Gold.Should().Be(goldBefore + 100);
    }

    [Fact]
    public async Task UpgradeBuilding_RandomUpgradeNotRolled_RollsAndGrantsToken()
    {
        var crate = Faker.WorldObject(itemName: "test_mystery_crate", className: BuildingClassType.Decoration, x: 10, y: 10);
        var headquarters = Faker.WorldObject(itemName: "mun_national_park_hq_2", className: BuildingClassType.Municipal, x: 20, y: 20);
        var player = Faker.Player(world: Faker.World(objects: [crate, headquarters]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);
        var storedCrate = storedPlayer.GetWorld().GetBuildingById(crate.WorldFlatId)!;

        storedCrate.ItemName.Should().Be("test_mystery_c");
        storedCrate.UpgradeItemName.Should().BeNull();
        storedPlayer.FeatureRollCounters.Should().ContainSingle(x => x.Feature == "lootTables" && x.Count == 1);
        storedPlayer.CountInventoryItem("test_mystery_c_token").Should().Be(1);
    }

    [Fact]
    public async Task UpgradeBuilding_RandomUpgradeAlreadyRolled_UsesStoredItemWithoutRolling()
    {
        var crate = Faker.WorldObject(itemName: "test_mystery_crate", className: BuildingClassType.Decoration, x: 10, y: 10);
        crate.SetUpgradeItemName("test_mystery_b");
        var player = Faker.Player(world: Faker.World(objects: [crate]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);
        var storedCrate = storedPlayer.GetWorld().GetBuildingById(crate.WorldFlatId)!;

        storedCrate.ItemName.Should().Be("test_mystery_b");
        storedCrate.UpgradeItemName.Should().BeNull();
        storedPlayer.FeatureRollCounters.Should().BeEmpty();
        storedPlayer.CountInventoryItem("test_mystery_b_token").Should().Be(1);
    }

    [Fact]
    public async Task UpgradeBuilding_MysteryCollectionFixedUpgrade_GrantsTokenWithoutRolling()
    {
        var crate = Faker.WorldObject(itemName: "test_mystery_fixed", className: BuildingClassType.Decoration, x: 10, y: 10);
        var player = Faker.Player(world: Faker.World(objects: [crate]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);

        storedPlayer.GetWorld().GetBuildingById(crate.WorldFlatId)!.ItemName.Should().Be("test_mystery_a");
        storedPlayer.FeatureRollCounters.Should().BeEmpty();
        storedPlayer.CountInventoryItem("test_mystery_a_token").Should().Be(1);
    }

    [Fact]
    public async Task UpgradeBuilding_MysteryCollectionLastToken_TradesCollectionIn()
    {
        var crate = Faker.WorldObject(itemName: "test_mystery_fixed", className: BuildingClassType.Decoration, x: 10, y: 10);
        var player = Faker.Player(world: Faker.World(objects: [crate]));
        player.AddItem("test_mystery_c_token");

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var goldBefore = player.Gold;
        Context.ChangeTracker.Clear();

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);

        storedPlayer.HasItem("test_mystery_a_token").Should().BeFalse();
        storedPlayer.HasItem("test_mystery_c_token").Should().BeFalse();
        storedPlayer.CountInventoryItem("test_mystery_reward").Should().Be(1);
        storedPlayer.Gold.Should().Be(goldBefore + 500);
        storedPlayer.Collections.Should().ContainSingle(x => x.Name == "test_mystery_collection" && x.TradeIns == 1);

        var orphanTokens = await Context.Set<InventoryItem>().AsNoTracking()
            .CountAsync(x => x.Name == "test_mystery_a_token" || x.Name == "test_mystery_c_token", TestContext.Current.CancellationToken);
        orphanTokens.Should().Be(0);
    }

    private async Task<Player> LoadPlayerAsync(Guid playerId)
    {
        Context.ChangeTracker.Clear();

        return await Context.Set<Player>()
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Worlds)
            .ThenInclude(x => x.Objects)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.Collections)
            .Include(x => x.InventoryItems)
            .Include(x => x.Quests)
            .FirstAsync(x => x.Id == playerId, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task UpgradeBuilding_NotEnoughUpgradeActions_ReturnsInvalidState()
    {
        var business = Faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed, x: 10, y: 10);
        business.SetUpgradeAction(4);
        var world = Faker.World(objects: [business]);
        var player = Faker.Player(world: world);
        player.SetLevel(2);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be((int)GameErrorType.InvalidState);
        business.ItemName.Should().Be("test_bus_upgradable");
        business.UpgradeActionCount.Should().Be(4);
    }

    [Fact]
    public async Task UpgradeBuilding_LevelTooLow_ReturnsInvalidState()
    {
        var business = Faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed, x: 10, y: 10);
        business.SetUpgradeAction(5);
        var world = Faker.World(objects: [business]);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be((int)GameErrorType.InvalidState);
        business.ItemName.Should().Be("test_bus_upgradable");
    }

    [Fact]
    public async Task UpgradeBuilding_Upgraded_RemovesOnlyTablesOfTheBuilding()
    {
        var business = Faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed, x: 10, y: 10, worldFlatId: 7);
        business.SetUpgradeAction(5);
        var player = Faker.Player(world: Faker.World(objects: [business]));
        player.SetLevel(2);
        player.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "7"));
        player.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Community", table: "test_global_z_table", source: "7"));
        player.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "8"));
        player.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "qm_test_global_table"));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var overrides = await GetOverrides(player.Id);

        overrides.Select(x => x.Source).Should().BeEquivalentTo(new[] { "8", "qm_test_global_table" });
    }

    [Fact]
    public async Task UpgradeBuilding_Rejected_KeepsTablesOfTheBuilding()
    {
        var business = Faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed, x: 10, y: 10, worldFlatId: 7);
        business.SetUpgradeAction(4);
        var player = Faker.Player(world: Faker.World(objects: [business]));
        player.SetLevel(2);
        player.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "7"));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be((int)GameErrorType.InvalidState);
        (await GetOverrides(player.Id)).Should().ContainSingle(x => x.Source == "7");
    }

    private async Task<List<GlobalTableOverride>> GetOverrides(Guid playerId)
    {
        Context.ChangeTracker.Clear();

        return await Context.Set<Player>()
            .Where(x => x.Id == playerId)
            .SelectMany(x => x.GlobalTableOverrides)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData(11,false)]
    [InlineData(12,true)]
    [InlineData(15,true)]
    public async Task WhaleRescue_MaterialGatePreservesCashAndConsumesOriginalMaterial(int count,bool succeeds)
    {
        var mother=Faker.WorldObject(itemName:"deco_whale_rescue_mama_1",className:BuildingClassType.RainbowDecoration,state:WorldObjectState.Static,x:10,y:10);
        var player=Faker.Player(world:Faker.World(objects:[mother]));
        player.AddItem("material_whalerescue_spyglass",count);
        var cash=player.Cash;
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var response=await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(10,10),player.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)(succeeds?GameErrorType.NoError:GameErrorType.InvalidState),Convert.ToInt32(response["errorType"]));
        var stored=await LoadPlayerAsync(player.Id);
        Assert.Equal(cash,stored.Cash);
        Assert.Equal(succeeds?0:count,stored.CountInventoryItem("material_whalerescue_spyglass"));
        Assert.Equal(succeeds?"deco_whale_rescue_mama_2":"deco_whale_rescue_mama_1",stored.GetWorld().GetBuildingById(mother.WorldFlatId)!.ItemName);
    }

    [Theory]
    [InlineData(3,false)]
    [InlineData(4,true)]
    public async Task WhaleRescue_FinalGateRequiresFourPlacedBabiesWithoutConsumingThem(int count,bool succeeds)
    {
        var mother=Faker.WorldObject(itemName:"deco_whale_rescue_mama_7",className:BuildingClassType.RainbowDecoration,state:WorldObjectState.Static,x:10,y:10,worldFlatId:1);
        var objects=new List<WorldObject>{mother};
        for(var i=0;i<count;i++)objects.Add(Faker.WorldObject(itemName:"deco_whale_rescue_baby",className:BuildingClassType.Decoration,state:WorldObjectState.Static,x:20+i*2,y:20,worldFlatId:i+2));
        var player=Faker.Player(world:Faker.World(objects:objects));
        var cash=player.Cash;
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var response=await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(10,10),player.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)(succeeds?GameErrorType.NoError:GameErrorType.InvalidState),Convert.ToInt32(response["errorType"]));
        var stored=await LoadPlayerAsync(player.Id);
        Assert.Equal(cash,stored.Cash);
        Assert.Equal(count,stored.GetWorld().Objects.Count(o=>o.ItemName=="deco_whale_rescue_baby"));
        Assert.Equal(succeeds?"deco_whale_rescue_mama_8":"deco_whale_rescue_mama_7",stored.GetWorld().GetBuildingById(mother.WorldFlatId)!.ItemName);
    }

    private static GameItem MaterialGate(params GateKey[] keys) => new()
    {
        Name="synthetic_gate",Type="municipal",Commodity=[],MasteryItems=[],
        Gates=new GatesContainer{Gates=[new GatesItem{Name="build",Type="inventory",Keys=keys.Cast<GateKey?>().ToList()}]}
    };

    [Fact]
    public void MaterialGateMissingLaterKeyPreservesEarlierInventory()
    {
        var player=Faker.Player();
        player.AddItem("material_whalerescue_spyglass",12);
        var gate=MaterialGate(new GateKey{Name="material_whalerescue_spyglass",Amount=4},
            new GateKey{Name="material_whalerescue_clippers",Amount=1});
        Assert.Throws<Exception>(()=>player.ConsumeInventoryGate(gate,"build"));
        Assert.Equal(12,player.CountInventoryItem("material_whalerescue_spyglass"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RepeatedMaterialKeysAreValidatedInOriginalOrder(bool removeAll)
    {
        var player=Faker.Player();
        player.AddItem("material_whalerescue_spyglass",12);
        var gate=MaterialGate(new GateKey{Name="material_whalerescue_spyglass",Amount=8,RemoveAllOnComplete=removeAll},
            new GateKey{Name="material_whalerescue_spyglass",Amount=5});
        Assert.Throws<Exception>(()=>player.ConsumeInventoryGate(gate,"build"));
        Assert.Equal(12,player.CountInventoryItem("material_whalerescue_spyglass"));
    }

    [Fact]
    public void ValidMaterialGateRetainsOriginalConsumption()
    {
        var player=Faker.Player();
        player.AddItem("material_whalerescue_spyglass",12);
        var gate=MaterialGate(new GateKey{Name="material_whalerescue_spyglass",Amount=4},
            new GateKey{Name="material_whalerescue_spyglass",Amount=3},
            new GateKey{Name="material_whalerescue_spyglass",Amount=8,KeepOnComplete=true});
        player.ConsumeInventoryGate(gate,"build");
        Assert.Equal(5,player.CountInventoryItem("material_whalerescue_spyglass"));
    }

    [Theory]
    [InlineData("test_upgrade_bad_price")]
    [InlineData("test_upgrade_malformed_price")]
    public async Task Upgrade_InvalidCashPricePreservesBuildingAndCash(string name)
    {
        var obj=Faker.WorldObject(itemName:name,className:BuildingClassType.Municipal,x:10,y:10);
        var player=Faker.Player(world:Faker.World(objects:[obj]));
        player.SetCash(100);
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var result=await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(10,10),player.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)GameErrorType.InvalidData,Convert.ToInt32(result["errorType"]));
        Assert.Equal(100,player.Cash);
        Assert.Equal(name,obj.ItemName);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var saved=await Context.Set<Player>().Include(x=>x.Worlds).ThenInclude(x=>x.Objects).SingleAsync(x=>x.Id==player.Id,TestContext.Current.CancellationToken);
        Assert.Equal(100,saved.Cash);
        Assert.Equal(name,Assert.Single(saved.GetWorld().Objects).ItemName);
    }

    [Theory]
    [InlineData(1,false)]
    [InlineData(2,true)]
    public async Task Upgrade_NormalMaterialGatePreflightPreservesCash(int amount,bool success)
    {
        var obj=Faker.WorldObject(itemName:"test_upgrade_material_gate",className:BuildingClassType.Municipal,x:10,y:10);
        var player=Faker.Player(world:Faker.World(objects:[obj]));
        player.AddItem("test_gate_material",amount);
        player.SetCash(100);
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var result=await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(10,10),player.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)(success?GameErrorType.NoError:GameErrorType.InvalidState),Convert.ToInt32(result["errorType"]));
        Assert.Equal(100,player.Cash);
        Assert.Equal(success?0:amount,player.CountInventoryItem("test_gate_material"));
        Assert.Equal(success?"test_mun_cash_upgradable_2":"test_upgrade_material_gate",obj.ItemName);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UpgradeMissingPayloadReturnsInvalidData(bool missingBuilding)
    {
        var request=new UpgradeBuildingRequest();
        if(missingBuilding)request.Building=null!;
        else request.Building.Position=null!;
        var result=await new UpgradeBuilding(Context).HandlePacket(request,Guid.Empty,TestContext.Current.CancellationToken);
        Assert.Equal((int)GameErrorType.InvalidData,Convert.ToInt32(result["errorType"]));
    }

    [Fact]
    public async Task StaleWhaleIdDoesNotConsumeMaterialsOrChangeStage()
    {
        var mother=Faker.WorldObject(itemName:"deco_whale_rescue_mama_1",className:BuildingClassType.RainbowDecoration,x:10,y:10,worldFlatId:7);
        var player=Faker.Player(world:Faker.World(objects:[mother]));
        player.AddItem("material_whalerescue_spyglass",12);
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var request=CreateUpgradeBuildingRequest(10,10);
        request.Building.Id=8;
        var result=await new UpgradeBuilding(Context).HandlePacket(request,player.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)GameErrorType.ForceReload,Convert.ToInt32(result["errorType"]));
        var saved=await LoadPlayerAsync(player.Id);
        Assert.Equal(12,saved.CountInventoryItem("material_whalerescue_spyglass"));
        Assert.Equal("deco_whale_rescue_mama_1",saved.GetWorld().GetBuildingById(7)!.ItemName);
    }

    [Theory]
    [InlineData(19,false)]
    [InlineData(20,true)]
    public async Task CitySignStageFourRequiresMaterialsAndAcceptsUniqueTemporaryId(int outlines,bool success)
    {
        var sign=Faker.WorldObject(itemName:"citySign_2x12_lvl4",className:BuildingClassType.CitySign,x:10,y:10,worldFlatId:7,tempId:90);
        var player=Faker.Player(world:Faker.World(objects:[sign]));
        player.SetCash(10000);
        player.Quests.Add(Quest.Create("qf_elder_citysign",4,QuestType.Active));
        player.AddItem("material_citysign_letter_stands",12);
        player.AddItem("material_citysign_brace",8);
        player.AddItem("material_citysign_steel_letters",6);
        player.AddItem("material_citysign_steel_outlines",outlines);
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var request=CreateUpgradeBuildingRequest(10,10);request.Building.Id=90;
        var result=await new UpgradeBuilding(Context).HandlePacket(request,player.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)(success?GameErrorType.NoError:GameErrorType.InvalidState),Convert.ToInt32(result["errorType"]));
        var saved=await LoadPlayerAsync(player.Id);
        Assert.Equal(10000,saved.Cash);
        Assert.Equal(success?0:outlines,saved.CountInventoryItem("material_citysign_steel_outlines"));
        Assert.Equal(success?"citySign_2x12_lvl5":"citySign_2x12_lvl4",saved.GetWorld().GetBuildingById(7)!.ItemName);
        var quest=saved.Quests.Single(q=>q.Name=="qf_elder_citysign");
        Assert.Equal(success?1:0,quest.Progress[1]);
        Assert.Equal(0,quest.Progress[2]);Assert.Equal(0,quest.Progress[3]);
    }

    [Theory]
    [InlineData("live",1)]
    [InlineData("stored",0)]
    [InlineData("deleted",0)]
    [InlineData("lower",0)]
    public void CitySignObjectiveRecognizesOnlyPlacedLevelFive(string scenario,int expected)
    {
        var sign=new WorldObject(scenario=="lower"?"citySign_2x12_lvl4":"citySign_2x12_lvl5",BuildingClassType.CitySign,null,
            scenario=="deleted",-1,WorldObjectState.Static,0,null,null,10,10,0,7);
        if(scenario=="stored")sign.StoreIn(8,0);
        var player=Faker.Player(world:Faker.World(objects:[sign]));
        var quest=Quest.Create("qf_elder_citysign",4,QuestType.Active);player.Quests.Add(quest);
        player.RefreshCitySignObjective();player.RefreshCitySignObjective();
        Assert.Equal(expected,quest.Progress[1]);
        Assert.Equal(0,quest.Progress[2]);Assert.Equal(0,quest.Progress[3]);
    }
}
