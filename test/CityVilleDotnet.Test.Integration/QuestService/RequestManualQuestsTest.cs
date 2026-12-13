using AwesomeAssertions;
using CityVilleDotnet.Api.Services.QuestService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CityVilleDotnet.Test.Integration.QuestService;

[Collection("Database")]
public class RequestManualQuestsTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task RequestManualQuests_ValidQuest()
    {
        var user = Faker.Player();

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new RequestManualQuests(Context, NullLogger<RequestManualQuests>.Instance);
        var request = new RequestManualQuestsRequest
        {
            Quests = ["qm_test_quest_with_sequel"]
        };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        var data = response["data"] as List<ASObject>;
        
        data.Should().NotBeNull();
        data.Should().HaveCount(1);
        data[0]["errorType"].Should().Be(0);
        data[0]["questName"].Should().Be("qm_test_quest_with_sequel");
        data[0]["questStarted"].Should().Be(true);

        var quest = await Context.Set<Quest>().FirstOrDefaultAsync(x => x.Name == "qm_test_quest_with_sequel", TestContext.Current.CancellationToken);
        quest.Should().NotBeNull();
        quest.QuestType.Should().Be(Domain.Enums.QuestType.Active);
    }

    [Fact]
    public async Task RequestManualQuests_LevelBelowRequired_DoesNotStartQuest()
    {
        var user = Faker.Player();

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new RequestManualQuests(Context, NullLogger<RequestManualQuests>.Instance);
        var request = new RequestManualQuestsRequest
        {
            Quests = ["qm_test_quest_high_level"]
        };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        var data = response["data"] as List<ASObject>;
        data.Should().NotBeNull();
        data.Should().HaveCount(0);

        var quest = await Context.Set<Quest>().FirstOrDefaultAsync(x => x.Name == "qm_test_quest_high_level", TestContext.Current.CancellationToken);
        quest.Should().BeNull();
    }

    [Fact]
    public async Task RequestManualQuests_LevelAboveRequired_StartsQuest()
    {
        var user = Faker.Player();
        user.SetLevel(50);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new RequestManualQuests(Context, NullLogger<RequestManualQuests>.Instance);
        var request = new RequestManualQuestsRequest
        {
            Quests = ["qm_test_quest_high_level"]
        };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        var data = response["data"] as List<ASObject>;
        data.Should().NotBeNull();
        data.Should().HaveCount(1);
        data[0]["questStarted"].Should().Be(true);

        var quest = await Context.Set<Quest>().FirstOrDefaultAsync(x => x.Name == "qm_test_quest_high_level", TestContext.Current.CancellationToken);
        quest.Should().NotBeNull();
        quest.QuestType.Should().Be(Domain.Enums.QuestType.Active);
    }

    [Theory]
    [InlineData(14,false)]
    [InlineData(15,true)]
    public async Task SingularManualQuestHonorsLevelAndGrantsOriginalStartItemExactlyOnce(int level,bool starts)
    {
        var user=Faker.Player();
        user.SetLevel(level);
        await Context.AddAsync(user,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var handler=new RequestManualQuest(Context,NullLogger<RequestManualQuest>.Instance);
        var request=new object[] {"qm_visitor_center"};
        var response=await handler.HandlePacket(request,user.Id,TestContext.Current.CancellationToken);
        var data=Assert.IsType<ASObject>(response["data"]);
        Assert.Equal(starts?1:0,Convert.ToInt32(data["questStarted"]));
        Context.ChangeTracker.Clear();
        var replay=await handler.HandlePacket(request,user.Id,TestContext.Current.CancellationToken);
        Assert.Equal(0,Convert.ToInt32(Assert.IsType<ASObject>(replay["data"])["questStarted"]));
        Context.ChangeTracker.Clear();
        var stored=await Context.Set<Player>().Include(p=>p.Quests).Include(p=>p.InventoryItems)
            .SingleAsync(p=>p.Id==user.Id,TestContext.Current.CancellationToken);
        Assert.Equal(starts?1:0,stored.Quests.Count(q=>q.Name=="qm_visitor_center"));
        Assert.Equal(starts?1:0,stored.CountInventoryItem("mun_visitorcenter"));
    }

    [Fact]
    public async Task SingularManualQuestRejectsMissingAndMalformedNames()
    {
        var user=Faker.Player();
        await Context.AddAsync(user,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler=new RequestManualQuest(Context,NullLogger<RequestManualQuest>.Instance);
        foreach(var value in new object?[]{null,""," ","unknown_campaign_quest",42})
        {
            var response=await handler.HandlePacket([value!],user.Id,TestContext.Current.CancellationToken);
            Assert.Equal(0,Convert.ToInt32(Assert.IsType<ASObject>(response["data"])["questStarted"]));
        }
        Assert.Empty(await Context.Set<Quest>().Where(q=>q.Name=="unknown_campaign_quest").ToListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RepeatedManualRequestsReturnCurrentQuestMetadataWithoutStartingTwice()
    {
        var user=Faker.Player();user.SetLevel(50);
        await Context.AddAsync(user,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var handler=new RequestManualQuests(Context,NullLogger<RequestManualQuests>.Instance);
        var request=new RequestManualQuestsRequest{Quests=["qm_visitor_center","qm_visitor_center","",null!]};
        var result=await handler.HandlePacket(request,user.Id,TestContext.Current.CancellationToken);
        Assert.Single(Assert.IsType<List<ASObject>>(result["data"]));
        Assert.True(Assert.IsType<ASObject>(result["metadata"]).ContainsKey("QuestComponent"));
        Context.ChangeTracker.Clear();
        var replay=await handler.HandlePacket(request,user.Id,TestContext.Current.CancellationToken);
        Assert.Empty(Assert.IsType<List<ASObject>>(replay["data"]));
        Assert.True(Assert.IsType<ASObject>(replay["metadata"]).ContainsKey("QuestComponent"));
        Context.ChangeTracker.Clear();
        var saved=await Context.Set<Player>().Include(p=>p.Quests).Include(p=>p.InventoryItems)
            .SingleAsync(p=>p.Id==user.Id,TestContext.Current.CancellationToken);
        Assert.Single(saved.Quests,q=>q.Name=="qm_visitor_center");
        Assert.Equal(1,saved.CountInventoryItem("mun_visitorcenter"));
    }

    [Fact]
    public async Task StartingPowerQuestRecognizesExistingInfrastructureWithoutSupply()
    {
        var station=new WorldObject("test_power_station",CityVilleDotnet.Domain.Enums.BuildingClassType.PowerStation,null,false,-1,
            CityVilleDotnet.Domain.Enums.WorldObjectState.Static,0,null,null,2,2,0,1);
        station.Supply(0,[12],0);
        var user=Faker.Player(world:Faker.World(objects:[station]));
        // Synthetic power quest declares level_block=99; exercise an eligible player.
        user.SetLevel(99);
        user.SetGoods(100);
        await Context.AddAsync(user,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var result=await new RequestManualQuests(Context,NullLogger<RequestManualQuests>.Instance)
            .HandlePacket(new RequestManualQuestsRequest{Quests=["qm_test_energy_bonus_refresh"]},user.Id,TestContext.Current.CancellationToken);
        Assert.Single(Assert.IsType<List<ASObject>>(result["data"]));
        Context.ChangeTracker.Clear();
        var saved=await Context.Set<Player>().Include(p=>p.Quests).SingleAsync(p=>p.Id==user.Id,TestContext.Current.CancellationToken);
        var q=saved.Quests.Single(q=>q.Name=="qm_test_energy_bonus_refresh");
        Assert.Equal(1,q.Progress[0]);Assert.Equal(0,q.Progress[4]);Assert.Equal(100,saved.Goods);
    }
}
