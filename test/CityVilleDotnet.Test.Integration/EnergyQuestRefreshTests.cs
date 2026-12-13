using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Common.Enums;
using Microsoft.EntityFrameworkCore;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;

namespace CityVilleDotnet.Test.Integration;

[Collection("Database")]
public class EnergyQuestRefreshTests(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private static WorldObject Station(int id, int effect)
    {
        var station = new WorldObject("test_power_station", BuildingClassType.PowerStation, null, false, -1, WorldObjectState.Static, 0, null, null, id * 2, id * 2, 0, id);
        station.Supply(0, [effect], 0);
        return station;
    }

    [Fact]
    public void RefreshCountsCombinedEnergyAndDoesNotIncrementSupplyTasks()
    {
        var first = Station(1, 5);
        var second = Station(2, 7);
        var stored = Station(3, 50);
        stored.StoreIn(1, 0);
        var player = Faker.Player(world: Faker.World(objects: [first, second, stored]));
        var quest = Quest.Create("qm_test_energy_bonus_refresh", 5, QuestType.Active);
        quest.Purchased[3] = 1;
        player.Quests.Add(quest);
        player.RefreshEnergyBonusObjectives();
        player.RefreshEnergyBonusObjectives();
        Assert.Equal(new[] { 1, 0, 0, 0, 0 }, quest.Progress);
        Assert.Equal(12, player.GetEnergyModifierTotal());
    }

    [Fact]
    public void RefreshPreservesCompletedAndPurchasedProgressAndRepairsTaskLength()
    {
        var player = Faker.Player(world: Faker.World(objects: [Station(1, 5)]));
        var active = Quest.Create("qm_test_energy_bonus_refresh", 2, QuestType.Active);
        active.Progress[0] = 1;
        active.Purchased[1] = 1;
        var completed = Quest.Create("qm_test_energy_bonus_refresh", 5, QuestType.Completed);
        player.Quests.Add(active);
        player.Quests.Add(completed);
        player.RefreshEnergyBonusObjectives();
        Assert.Equal(new[] { 1, 0, 0, 0, 0 }, active.Progress);
        Assert.Equal(new[] { 0, 1, 0, 0, 0 }, active.Purchased);
        Assert.All(completed.Progress, value => Assert.Equal(0, value));
    }

    [Fact]
    public void EnergyTotalsDoNotOverflowWithMultipleLargeModifiers()
    {
        var player = Faker.Player(world: Faker.World(objects: [Station(1, int.MaxValue), Station(2, 100)]));
        Assert.Equal(int.MaxValue, player.GetEnergyModifierTotal());
        Assert.Equal(int.MaxValue, player.GetEnergyMax());
    }

    [Fact]
    public void SnapshotRefreshRecoversSingleObjectivesWithoutCountingAdditionalSupply()
    {
        var active = Station(1, 5);
        var stored = Station(2, 50);
        stored.StoreIn(1, 0);
        var player = Faker.Player(world: Faker.World(objects: [active, stored]));
        var quest = Quest.Create("qm_test_power_snapshot", 5, QuestType.Active);
        player.Quests.Add(quest);
        player.RefreshEnergyBonusObjectives();
        player.RefreshEnergyBonusObjectives();
        Assert.Equal(new[] { 1, 1, 0, 0, 0 }, quest.Progress);
    }

    [Theory]
    [InlineData("")]
    [InlineData("unknown_mode")]
    public async Task InvalidStreakModeDoesNotChargeOrAdvance(string mode)
    {
        var target = new WorldObject("test_power_station", BuildingClassType.PowerStation, null, false, -1, WorldObjectState.Static, 0, null, null, 2, 2, 0, 1);
        var player = Faker.Player(world: Faker.World(objects: [target]));
        player.SetGoods(100);
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var request = Request("supply");
        request.GameMode = mode;
        var response = await new StreakData(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);
        Assert.Equal((int)GameErrorType.InvalidData, Convert.ToInt32(response["errorType"]));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(x => x.Worlds).ThenInclude(x => x.Objects)
            .FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        Assert.Equal(100, saved.Goods);
        Assert.Equal(0, saved.GetWorld().GetBuildingById(1)!.EnergyModifier);
    }

    private static StreakDataRequest Request(string? action) => new()
    {
        ObjectId = 1, GameMode = "test_supply",
        ExtraData = new() { ["action"] = action! }
    };

    [Theory]
    [InlineData(100, "supply", 0, 90, 5, 1)]
    [InlineData(9, "supply", (int)GameErrorType.NotEnoughMoney, 9, 0, 0)]
    [InlineData(100, null, (int)GameErrorType.InvalidData, 100, 0, 0)]
    public async Task SupplyRpcPersistsOnlyAcceptedSupply(int goods, string? action, int expected, int balance, int effect, int progress)
    {
        var target = new WorldObject("test_power_station", BuildingClassType.PowerStation, null, false, -1, WorldObjectState.Static, 0, null, null, 2, 2, 0, 1);
        var player = Faker.Player(world: Faker.World(objects: [target, Station(2, 7)]));
        player.SetGoods(goods);
        player.Quests.Add(Quest.Create("qm_test_energy_bonus_refresh", 5, QuestType.Active));
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var response = await new StreakData(Context).HandlePacket(Request(action), player.Id, TestContext.Current.CancellationToken);
        Assert.Equal(expected, Convert.ToInt32(response["errorType"]));
        if (effect > 0)
        {
            Context.ChangeTracker.Clear();
            var replay = await new StreakData(Context).HandlePacket(Request("supply"), player.Id, TestContext.Current.CancellationToken);
            Assert.Equal((int)GameErrorType.InvalidState, Convert.ToInt32(replay["errorType"]));
        }
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(x => x.Worlds).ThenInclude(x => x.Objects)
            .Include(x => x.Quests).FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        Assert.Equal(balance, saved.Goods);
        Assert.Equal(effect, saved.GetWorld().GetBuildingById(1)!.EnergyModifier);
        var quest = saved.Quests.Single(q => q.Name == "qm_test_energy_bonus_refresh");
        Assert.Equal(progress, quest.Progress[0]);
        Assert.Equal(progress, quest.Progress[4]);
    }

    [Fact]
    public void MalformedQuestMetadataDoesNotBlockValidEnergyObjective()
    {
        var player=Faker.Player(world:Faker.World(objects:[Station(1,12)]));
        var quest=Quest.Create("qm_test_invalid_tasks",9,QuestType.Active);
        player.Quests.Add(quest);
        player.HandleQuestsProgress("");
        Assert.Equal(new[]{0,0,0,0,0,0,0,0,1},quest.Progress);
        player.HandleQuestsProgress("");
        Assert.Equal(new[]{0,0,0,0,0,0,0,0,1},quest.Progress);
    }

    [Theory]
    [InlineData(50,3,true)]
    [InlineData(49,3,false)]
    [InlineData(50,2,false)]
    public void ResumesOnlyMissingFourthAfterCompletedPredecessors(int level,int completed,bool expected)
    {
        var player=Faker.Player();
        player.SetLevel(level);
        for(var i=1;i<=completed;i++) player.Quests.Add(Quest.Create("q_governor_run_act2_vampire_"+i,1,QuestType.Completed));
        player.Quests.Add(Quest.Create(GovernorQuestCompatibility.Wrong,1,QuestType.Active));
        var gold=player.Gold;
        Assert.Equal(expected,player.ResumeGovernorVampireFourth());
        Assert.False(player.ResumeGovernorVampireFourth());
        Assert.Equal(expected?1:0,player.Quests.Count(q=>q.Name==GovernorQuestCompatibility.Fourth));
        Assert.Equal(QuestType.Active,player.Quests.Single(q=>q.Name==GovernorQuestCompatibility.Wrong).QuestType);
        Assert.Equal(gold,player.Gold);
    }

    [Fact]
    public void InvalidActionContextAndRegexDoNotInterruptOtherObjectives()
    {
        var player=Faker.Player(world:Faker.World(objects:[Faker.WorldObject(itemName:"res_cottage3",className:BuildingClassType.Residence)]));
        var quest=Quest.Create("qm_test_resilient_actions",8,QuestType.Active);
        player.Quests.Add(quest);
        foreach(var action in new[]{"harvestByClass","harvestItemByName","harvestByKeyword","capturePreyByID","harvestResidenceByRegEx"})
            player.HandleQuestsProgress(action);
        player.HandleQuestsProgress("harvestByKeyword",itemName:"unknown_item");
        player.HandleQuestsProgress("harvestResidenceByRegEx",itemName:"res_cottage3");
        player.HandleQuestsProgress("harvestItemByName",itemName:"res_cottage3");
        Assert.Equal(new[]{0,1,0,0,0,1,0,1},quest.Progress);
    }

    [Fact]
    public void DuplicateActiveInitQuestsDoNotChargeMaterials()
    {
        var player=Faker.Player();
        player.AddItem("test_pamphlet",10);
        var first=Quest.Create("qm_test_consume_items",2,QuestType.Active);
        var second=Quest.Create(first.Name,2,QuestType.Active);
        player.Quests.Add(first);player.Quests.Add(second);
        Assert.Empty(player.ConsumeQuestInitItems());
        Assert.Equal(10,player.CountInventoryItem("test_pamphlet"));
        Assert.Equal(0,first.Progress[0]);Assert.Equal(0,second.Progress[0]);
    }

    [Theory]
    [InlineData(-1,0)]
    [InlineData(0,-1)]
    public void InvalidInitCountersDoNotChargeMaterials(int progress,int purchased)
    {
        var player=Faker.Player();
        player.AddItem("test_pamphlet",10);
        var quest=Quest.Create("qm_test_consume_items",2,QuestType.Active);
        quest.Progress[0]=progress;quest.Purchased[0]=purchased;
        player.Quests.Add(quest);
        Assert.Empty(player.ConsumeQuestInitItems());
        Assert.Equal(10,player.CountInventoryItem("test_pamphlet"));
        Assert.Equal(progress,quest.Progress[0]);Assert.Equal(purchased,quest.Purchased[0]);
    }

    [Fact]
    public void PassivePowerRefreshDecaysOnlyEligibleStationsWithoutChargingGoods()
    {
        var previous=CityVilleDotnet.Common.Utils.ServerUtils.TimeProvider;
        var clock=new Microsoft.Extensions.Time.Testing.FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(1700000000));
        CityVilleDotnet.Common.Utils.ServerUtils.TimeProvider=clock;
        try
        {
            var first=Station(1,5);
            var stored=Station(2,7);stored.StoreIn(1,0);
            var ignored=new WorldObject("unknown_power_definition",BuildingClassType.PowerStation,null,false,-1,WorldObjectState.Static,0,null,null,8,8,0,3);
            ignored.Supply(0,[8],0);
            var except=Station(4,9);
            var player=Faker.Player(world:Faker.World(objects:[first,stored,ignored,except]));
            player.SetGoods(100);
            var quest=Quest.Create("qm_test_energy_bonus_refresh",5,QuestType.Active);
            player.Quests.Add(quest);
            clock.Advance(TimeSpan.FromSeconds(7201));
            player.RefreshPowerTimers(except);
            Assert.Null(first.ActivationTime);
            Assert.Equal(3,first.EnergyModifier);
            Assert.Equal(-1,first.StreakLength);
            Assert.Equal(7,stored.EnergyModifier);
            Assert.Equal(8,ignored.EnergyModifier);
            Assert.Equal(9,except.EnergyModifier);
            var timestamp=first.InactiveTime;
            player.RefreshPowerTimers(except);
            Assert.Equal(timestamp,first.InactiveTime);
            Assert.Equal(3,first.EnergyModifier);
            Assert.Equal(100,player.Goods);
            Assert.All(quest.Progress,n=>Assert.Equal(0,n));
        }
        finally{CityVilleDotnet.Common.Utils.ServerUtils.TimeProvider=previous;}
    }

    [Theory]
    [InlineData(-1,"test_supply","supply")]
    [InlineData(1,"","supply")]
    [InlineData(1,"test_supply",null)]
    public async Task InvalidPowerPacketIsRejectedBeforePlayerLookup(int id,string mode,string? action)
    {
        var request=Request(action);request.ObjectId=id;request.GameMode=mode;
        var response=await new StreakData(Context).HandlePacket(request,Guid.Empty,TestContext.Current.CancellationToken);
        Assert.Equal((int)GameErrorType.InvalidData,Convert.ToInt32(response["errorType"]));
    }

    [Fact]
    public async Task AcceptedSupplyReconcilesOtherExpiredStationBeforeQuestSnapshot()
    {
        var previous=CityVilleDotnet.Common.Utils.ServerUtils.TimeProvider;
        var clock=new Microsoft.Extensions.Time.Testing.FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(1700000000));
        CityVilleDotnet.Common.Utils.ServerUtils.TimeProvider=clock;
        try
        {
            var old=Station(2,7);
            var target=new WorldObject("test_power_station",BuildingClassType.PowerStation,null,false,-1,WorldObjectState.Static,0,null,null,2,2,0,1);
            var player=Faker.Player(world:Faker.World(objects:[target,old]));
            player.SetGoods(100);
            player.Quests.Add(Quest.Create("qm_test_energy_bonus_refresh",5,QuestType.Active));
            await Context.AddAsync(player,TestContext.Current.CancellationToken);
            await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
            Context.ChangeTracker.Clear();
            clock.Advance(TimeSpan.FromSeconds(7201));
            var response=await new StreakData(Context).HandlePacket(Request("supply"),player.Id,TestContext.Current.CancellationToken);
            Assert.Equal(0,Convert.ToInt32(response["errorType"]));
            Context.ChangeTracker.Clear();
            var saved=await Context.Set<Player>().Include(p=>p.Worlds).ThenInclude(w=>w.Objects).Include(p=>p.Quests)
                .SingleAsync(p=>p.Id==player.Id,TestContext.Current.CancellationToken);
            Assert.Equal(90,saved.Goods);
            Assert.Equal(5,saved.GetWorld().GetBuildingById(2)!.EnergyModifier);
            Assert.Equal(0,saved.Quests.Single(q=>q.Name=="qm_test_energy_bonus_refresh").Progress[0]);
            Assert.Equal(1,saved.Quests.Single(q=>q.Name=="qm_test_energy_bonus_refresh").Progress[4]);
        }
        finally{CityVilleDotnet.Common.Utils.ServerUtils.TimeProvider=previous;}
    }
}
