using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Franchise;
using CityVilleDotnet.Factory.FranchiseLocation;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class HarvestTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const long OneHourMs = 3_600_000;

    private static HarvestRequest CreateHarvestRequest(int x, int y)
    {
        return new HarvestRequest
        {
            Building = new BuildingHarvestRequest
            {
                Position = new PerformActionPositionRequest { X = x, Y = y, Z = 0 }
            }
        };
    }

    [Fact]
    public async Task Harvest_ResidenceNotGrown_ThrowsException()
    {
        var residence = Faker.WorldObject(itemName: "res_cottage3", className: BuildingClassType.Residence, state: WorldObjectState.Planted, plantTime: ServerUtils.GetCurrentTime(), x: 10, y: 10);
        var world = Faker.World(objects: [residence]);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Harvest(Context, NullLogger<Harvest>.Instance, new ConfigurationBuilder().Build());

        var goldBefore = player.Gold;
        var energyBefore = player.Energy;
        var response = await handler.HandlePacket(CreateHarvestRequest(10, 10), player.Id, TestContext.Current.CancellationToken);
        Assert.Equal((int)CityVilleDotnet.Common.Enums.GameErrorType.InvalidState, Convert.ToInt32(response["errorType"]));
        Assert.Equal(goldBefore, player.Gold);
        Assert.Equal(energyBefore, player.Energy);
    }

    [Fact]
    public async Task Harvest_GrownResidence_ReturnsCoinYieldAndReplants()
    {
        var residence = Faker.WorldObject(itemName: "res_cottage3", className: BuildingClassType.Residence, state: WorldObjectState.Planted, plantTime: ServerUtils.GetCurrentTime() - OneHourMs, x: 10, y: 10);
        var world = Faker.World(objects: [residence]);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var timeBefore = ServerUtils.GetCurrentTime();
        var handler = new Harvest(Context, NullLogger<Harvest>.Instance, new ConfigurationBuilder().Build());

        var response = await handler.HandlePacket(CreateHarvestRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var data = response["data"] as ASObject;

        data.Should().NotBeNull();
        data["retCoinYield"].Should().Be(20);

        var updatedResidence = await Context.Set<WorldObject>().FirstAsync(x => x.Id == residence.Id, TestContext.Current.CancellationToken);

        updatedResidence.State.Should().Be(WorldObjectState.Planted);
        updatedResidence.PlantTime.Should().BeGreaterThanOrEqualTo(timeBefore);
    }

    [Fact]
    public async Task Harvest_WithClientEnqueueTime_ReplantsAtClientTime()
    {
        var startTime = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        ServerUtils.TimeProvider = new FakeTimeProvider(startTime);
        var residence = Faker.WorldObject(itemName: "res_cottage3", className: BuildingClassType.Residence, state: WorldObjectState.Planted, plantTime: ServerUtils.GetCurrentTime() - OneHourMs, x: 10, y: 10);
        var world = Faker.World(objects: [residence]);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var clientEnqueueTime = startTime.AddSeconds(-20).ToUnixTimeSeconds();
        var request = CreateHarvestRequest(10, 10);
        request.ClientEnqueueTime = clientEnqueueTime;

        var handler = new Harvest(Context, NullLogger<Harvest>.Instance, new ConfigurationBuilder().Build());

        var response = await handler.HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var updatedResidence = await Context.Set<WorldObject>().FirstAsync(x => x.Id == residence.Id, TestContext.Current.CancellationToken);

        updatedResidence.State.Should().Be(WorldObjectState.Planted);
        updatedResidence.PlantTime.Should().Be(clientEnqueueTime * 1000);
    }

    [Fact]
    public async Task Harvest_GrownPlot_PlowsClearsContractAndIncrementsMastery()
    {
        var plot = Faker.WorldObject(itemName: "plot_crop", className: BuildingClassType.Plot, contractName: "plot_strawberries", state: WorldObjectState.Grown, x: 10, y: 10);
        var world = Faker.World(objects: [plot]);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Harvest(Context, NullLogger<Harvest>.Instance, new ConfigurationBuilder().Build());

        var response = await handler.HandlePacket(CreateHarvestRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var data = response["data"] as ASObject;

        data!["retCoinYield"].Should().Be(50);

        var updatedPlot = await Context.Set<WorldObject>().FirstAsync(x => x.Id == plot.Id, TestContext.Current.CancellationToken);

        updatedPlot.State.Should().Be(WorldObjectState.Plowed);
        updatedPlot.ContractName.Should().BeNull();

        player.Masteries.Should().ContainSingle(x => x.ItemName == "plot_strawberries" && x.Count == 1);
    }

    [Fact]
    public async Task Harvest_ClosedHarvestableBusiness_ClosesWithoutEnergyCost()
    {
        var business = Faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.ClosedHarvestable, x: 10, y: 10);
        var world = Faker.World(objects: [business]);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var energyBefore = player.Energy;
        var handler = new Harvest(Context, NullLogger<Harvest>.Instance, new ConfigurationBuilder().Build());

        var response = await handler.HandlePacket(CreateHarvestRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var updatedBusiness = await Context.Set<WorldObject>().FirstAsync(x => x.Id == business.Id, TestContext.Current.CancellationToken);

        updatedBusiness.State.Should().Be(WorldObjectState.Closed);
        updatedBusiness.Visits.Should().Be(0);
        player.Energy.Should().Be(energyBefore);
    }

    [Fact]
    public async Task Harvest_OpenBusiness_ThrowsException()
    {
        var business = Faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Open, x: 10, y: 10);
        var world = Faker.World(objects: [business]);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Harvest(Context, NullLogger<Harvest>.Instance, new ConfigurationBuilder().Build());

        var goldBefore = player.Gold;
        var energyBefore = player.Energy;
        var response = await handler.HandlePacket(CreateHarvestRequest(10, 10), player.Id, TestContext.Current.CancellationToken);
        Assert.Equal((int)CityVilleDotnet.Common.Enums.GameErrorType.InvalidState, Convert.ToInt32(response["errorType"]));
        Assert.Equal(goldBefore, player.Gold);
        Assert.Equal(energyBefore, player.Energy);
    }

    [Fact]
    public async Task Harvest_ClosedHarvestableBusinessWithEnergyCost_RemovesEnergy()
    {
        var business = Faker.WorldObject(itemName: "test_bus_energy", className: BuildingClassType.Business, state: WorldObjectState.ClosedHarvestable, x: 10, y: 10);
        var world = Faker.World(objects: [business]);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var energyBefore = player.Energy;
        var handler = new Harvest(Context, NullLogger<Harvest>.Instance, new ConfigurationBuilder().Build());

        var response = await handler.HandlePacket(CreateHarvestRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        player.Energy.Should().Be(energyBefore - 1);
    }

    // Business.as only charges harvestEnergyCost when the business is not franchise supplied, and a supplied franchise is harvestable in any state
    [Fact]
    public async Task Harvest_FranchiseSuppliedBusiness_NoEnergyCostAndConsumesCommodity()
    {
        var location = Faker.FranchiseLocation(commodityLeft: 10);
        var owner = Faker.Player();
        owner.Franchises.Add(Faker.Franchise(franchiseType: "test_bus_energy", locations: [location]));

        await Context.AddAsync(owner, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var business = Faker.WorldObject(itemName: "test_bus_energy", className: BuildingClassType.Business, state: WorldObjectState.Closed, x: 10, y: 10);
        business.SetFranchiseLocation(location, owner.Snuid.ToString());
        var world = Faker.World(objects: [business]);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var energyBefore = player.Energy;
        var handler = new Harvest(Context, NullLogger<Harvest>.Instance, new ConfigurationBuilder().Build());

        var response = await handler.HandlePacket(CreateHarvestRequest(10, 10), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        player.Energy.Should().Be(energyBefore);

        var updatedLocation = await Context.Set<FranchiseLocation>().FirstAsync(x => x.Id == location.Id, TestContext.Current.CancellationToken);

        updatedLocation.CommodityLeft.Should().Be(0);
        updatedLocation.CustomersServed.Should().Be(1);

        var updatedBusiness = await Context.Set<WorldObject>().FirstAsync(x => x.Id == business.Id, TestContext.Current.CancellationToken);

        updatedBusiness.State.Should().Be(WorldObjectState.Closed);
    }

    [Fact]
    public async Task Harvest_ShortCycleRejectsRepeatedQueuedTimestampButAllowsNewCycle()
    {
        var previous=ServerUtils.TimeProvider;
        var start=DateTimeOffset.FromUnixTimeSeconds(1700000000L);
        var clock=new FakeTimeProvider(start);
        ServerUtils.TimeProvider=clock;
        try
        {
            var building=Faker.WorldObject(itemName:"test_mun_short_cycle",className:BuildingClassType.Municipal,
                state:WorldObjectState.Planted,plantTime:ServerUtils.GetCurrentTime()-OneHourMs,x:10,y:10);
            var player=Faker.Player(world:Faker.World(objects:[building]));
            await Context.AddAsync(player,TestContext.Current.CancellationToken);
            await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
            Context.ChangeTracker.Clear();
            var handler=new Harvest(Context,NullLogger<Harvest>.Instance,new ConfigurationBuilder().Build());
            var request=CreateHarvestRequest(10,10);
            request.ClientEnqueueTime=start.AddSeconds(-20).ToUnixTimeSeconds();
            var first=await handler.HandlePacket(request,player.Id,TestContext.Current.CancellationToken);
            Assert.Equal(0,Convert.ToInt32(first["errorType"]));
            Context.ChangeTracker.Clear();
            var before=await Context.Set<Player>().AsNoTracking().FirstAsync(x=>x.Id==player.Id,TestContext.Current.CancellationToken);
            var replay=await handler.HandlePacket(request,player.Id,TestContext.Current.CancellationToken);
            Assert.Equal((int)CityVilleDotnet.Common.Enums.GameErrorType.InvalidState,Convert.ToInt32(replay["errorType"]));
            Context.ChangeTracker.Clear();
            var after=await Context.Set<Player>().AsNoTracking().FirstAsync(x=>x.Id==player.Id,TestContext.Current.CancellationToken);
            Assert.Equal(before.Gold,after.Gold);
            Assert.Equal(before.Energy,after.Energy);
            clock.Advance(TimeSpan.FromSeconds(10));
            request.ClientEnqueueTime=clock.GetUtcNow().ToUnixTimeSeconds();
            var next=await handler.HandlePacket(request,player.Id,TestContext.Current.CancellationToken);
            Assert.Equal(0,Convert.ToInt32(next["errorType"]));
        }
        finally {ServerUtils.TimeProvider=previous;}
    }

    [Theory]
    [InlineData("test_mun_bad_harvest_energy")]
    [InlineData("test_mun_invalid_harvest_energy")]
    [InlineData("test_mun_overflow_harvest_energy")]
    public async Task Harvest_InvalidEnergyMetadataDoesNotMutateCity(string itemName)
    {
        var building=Faker.WorldObject(itemName:itemName,className:BuildingClassType.Municipal,
            state:WorldObjectState.Planted,plantTime:ServerUtils.GetCurrentTime()-OneHourMs,x:10,y:10);
        var player=Faker.Player(world:Faker.World(objects:[building]));
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var gold=player.Gold;var energy=player.Energy;var planted=building.PlantTime;
        Context.ChangeTracker.Clear();
        var response=await new Harvest(Context,NullLogger<Harvest>.Instance,new ConfigurationBuilder().Build())
            .HandlePacket(CreateHarvestRequest(10,10),player.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)CityVilleDotnet.Common.Enums.GameErrorType.InvalidData,Convert.ToInt32(response["errorType"]));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var saved=await Context.Set<Player>().Include(x=>x.Worlds).ThenInclude(x=>x.Objects)
            .FirstAsync(x=>x.Id==player.Id,TestContext.Current.CancellationToken);
        Assert.Equal(gold,saved.Gold);Assert.Equal(energy,saved.Energy);
        Assert.Equal(planted,saved.GetWorld().GetBuildingByCoord(10,10,0)!.PlantTime);
    }

    [Fact]
    public async Task Harvest_MissingCoordinateReturnsControlledError()
    {
        var player=Faker.Player(world:Faker.World(objects:[]));
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var response=await new Harvest(Context,NullLogger<Harvest>.Instance,new ConfigurationBuilder().Build())
            .HandlePacket(CreateHarvestRequest(10,10),player.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)CityVilleDotnet.Common.Enums.GameErrorType.ForceReload,Convert.ToInt32(response["errorType"]));
    }

    [Fact]
    public async Task Harvest_QuestRefreshUsesOtherBuildingsAndCompletedPredecessors()
    {
        var residence=Faker.WorldObject(itemName:"res_cottage3",className:BuildingClassType.Residence,state:WorldObjectState.Grown,x:10,y:10,worldFlatId:1);
        var bakery=Faker.WorldObject(itemName:"bus_bakery",className:BuildingClassType.Business,state:WorldObjectState.Closed,x:20,y:20,worldFlatId:2);
        var player=Faker.Player(world:Faker.World(objects:[residence,bakery]));
        player.Quests.Add(Quest.Create("qm_test_quest_with_init",1,QuestType.Completed));
        player.Quests.Add(Quest.Create("qm_test_harvest_full_snapshot",3,QuestType.Active));
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var handler=new Harvest(Context,NullLogger<Harvest>.Instance,new ConfigurationBuilder().Build());
        var result=await handler.HandlePacket(CreateHarvestRequest(10,10),player.Id,TestContext.Current.CancellationToken);
        Assert.Equal(0,Convert.ToInt32(result["errorType"]));
        Context.ChangeTracker.Clear();
        var saved=await Context.Set<Player>().Include(p=>p.Quests).SingleAsync(p=>p.Id==player.Id,TestContext.Current.CancellationToken);
        Assert.Equal(new[]{1,1,1},saved.Quests.Single(q=>q.Name=="qm_test_harvest_full_snapshot").Progress);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Harvest_MissingPayloadReturnsControlledError(bool missingBuilding)
    {
        var handler=new Harvest(Context,NullLogger<Harvest>.Instance,new ConfigurationBuilder().Build());
        var request=new HarvestRequest();
        if(missingBuilding)request.Building=null!;
        else request.Building.Position=null!;
        var response=await handler.HandlePacket(request,Guid.Empty,TestContext.Current.CancellationToken);
        Assert.Equal((int)CityVilleDotnet.Common.Enums.GameErrorType.InvalidData,Convert.ToInt32(response["errorType"]));
    }

    [Fact]
    public async Task Harvest_UnknownItemReturnsErrorBeforeChangingResources()
    {
        var building=Faker.WorldObject(itemName:"unknown_harvest_item",className:BuildingClassType.Municipal,
            state:WorldObjectState.Grown,x:10,y:10);
        var player=Faker.Player(world:Faker.World(objects:[building]));
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var gold=player.Gold;var energy=player.Energy;
        Context.ChangeTracker.Clear();
        var response=await new Harvest(Context,NullLogger<Harvest>.Instance,new ConfigurationBuilder().Build())
            .HandlePacket(CreateHarvestRequest(10,10),player.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)CityVilleDotnet.Common.Enums.GameErrorType.InvalidData,Convert.ToInt32(response["errorType"]));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var saved=await Context.Set<Player>().SingleAsync(p=>p.Id==player.Id,TestContext.Current.CancellationToken);
        Assert.Equal(gold,saved.Gold);Assert.Equal(energy,saved.Energy);
    }

    [Fact]
    public async Task Harvest_MasteryThresholdIsVisibleInSameAction()
    {
        var plot=Faker.WorldObject(itemName:"plot_crop",className:BuildingClassType.Plot,
            contractName:"plot_strawberries",state:WorldObjectState.Grown,x:10,y:10);
        var player=Faker.Player(world:Faker.World(objects:[plot]));
        for(var n=0;n<49;n++)player.IncrementMastery("plot_strawberries");
        player.Quests.Add(Quest.Create("qm_test_harvest_mastery_immediate",1,QuestType.Active));
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var response=await new Harvest(Context,NullLogger<Harvest>.Instance,new ConfigurationBuilder().Build())
            .HandlePacket(CreateHarvestRequest(10,10),player.Id,TestContext.Current.CancellationToken);
        Assert.Equal(0,Convert.ToInt32(response["errorType"]));
        Context.ChangeTracker.Clear();
        var saved=await Context.Set<Player>().Include(p=>p.Quests).Include(p=>p.Masteries)
            .SingleAsync(p=>p.Id==player.Id,TestContext.Current.CancellationToken);
        Assert.Equal(50,saved.Masteries.Single(m=>m.ItemName=="plot_strawberries").Count);
        Assert.Equal(1,saved.Quests.Single(q=>q.Name=="qm_test_harvest_mastery_immediate").Progress[0]);
    }

    [Fact]
    public async Task ParkHarvestStartsOriginalShortCycleAtServerTimeAndRejectsImmediateReplay()
    {
        var previous=ServerUtils.TimeProvider;
        var clock=new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(1800000000));
        ServerUtils.TimeProvider=clock;
        try
        {
            var park=Faker.WorldObject(itemName:"mun_national_park_hq_4",className:BuildingClassType.Municipal,
                state:WorldObjectState.Planted,plantTime:ServerUtils.GetCurrentTime()-120000,x:10,y:10,worldFlatId:1);
            var player=Faker.Player(world:Faker.World(objects:[park]));
            await Context.AddAsync(player,TestContext.Current.CancellationToken);
            await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
            Context.ChangeTracker.Clear();
            var handler=new Harvest(Context,NullLogger<Harvest>.Instance,new ConfigurationBuilder().Build());
            var request=CreateHarvestRequest(10,10);
            request.Building.Id=1;request.ClientEnqueueTime=clock.GetUtcNow().ToUnixTimeSeconds()-20;
            var result=await handler.HandlePacket(request,player.Id,TestContext.Current.CancellationToken);
            Assert.Equal(0,Convert.ToInt32(result["errorType"]));
            Context.ChangeTracker.Clear();
            var saved=await Context.Set<Player>().Include(p=>p.Worlds).ThenInclude(w=>w.Objects)
                .SingleAsync(p=>p.Id==player.Id,TestContext.Current.CancellationToken);
            Assert.Equal(ServerUtils.GetCurrentTime(),saved.GetWorld().GetBuildingById(1)!.PlantTime);
            var gold=saved.Gold;var energy=saved.Energy;
            Context.ChangeTracker.Clear();
            var replay=await handler.HandlePacket(request,player.Id,TestContext.Current.CancellationToken);
            Assert.NotEqual(0,Convert.ToInt32(replay["errorType"]));
            Context.ChangeTracker.Clear();
            var after=await Context.Set<Player>().SingleAsync(p=>p.Id==player.Id,TestContext.Current.CancellationToken);
            Assert.Equal(gold,after.Gold);Assert.Equal(energy,after.Energy);
            clock.Advance(TimeSpan.FromSeconds(2));
            Context.ChangeTracker.Clear();
            request.ClientEnqueueTime=clock.GetUtcNow().ToUnixTimeSeconds();
            var next=await handler.HandlePacket(request,player.Id,TestContext.Current.CancellationToken);
            Assert.Equal(0,Convert.ToInt32(next["errorType"]));
        }
        finally{ServerUtils.TimeProvider=previous;}
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HarvestRejectsStaleIdOrAmbiguousCoordinatesWithoutChangingResources(bool ambiguous)
    {
        var first=Faker.WorldObject(itemName:"res_cottage3",className:BuildingClassType.Residence,
            state:WorldObjectState.Grown,x:10,y:10,worldFlatId:1);
        var second=Faker.WorldObject(itemName:"res_cottage3",className:BuildingClassType.Residence,
            state:WorldObjectState.Grown,x:ambiguous?10:20,y:10,worldFlatId:2);
        var player=Faker.Player(world:Faker.World(objects:[first,second]));
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var gold=player.Gold;var energy=player.Energy;
        Context.ChangeTracker.Clear();
        var request=CreateHarvestRequest(10,10);request.Building.Id=ambiguous?1:2;
        var response=await new Harvest(Context,NullLogger<Harvest>.Instance,new ConfigurationBuilder().Build())
            .HandlePacket(request,player.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)CityVilleDotnet.Common.Enums.GameErrorType.ForceReload,Convert.ToInt32(response["errorType"]));
        Context.ChangeTracker.Clear();
        var saved=await Context.Set<Player>().Include(p=>p.Worlds).ThenInclude(w=>w.Objects)
            .SingleAsync(p=>p.Id==player.Id,TestContext.Current.CancellationToken);
        Assert.Equal(gold,saved.Gold);Assert.Equal(energy,saved.Energy);
        Assert.All(saved.GetWorld().Objects,o=>Assert.Equal(WorldObjectState.Grown,o.State));
    }

    [Fact]
    public void ImpossibleEnqueueTimestampCannotOverflowIntoPast()
    {
        var previous=ServerUtils.TimeProvider;
        ServerUtils.TimeProvider=new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(1800000000));
        try{Assert.Equal(ServerUtils.GetCurrentTime(),ServerUtils.GetActionTime(long.MaxValue));}
        finally{ServerUtils.TimeProvider=previous;}
    }
}
