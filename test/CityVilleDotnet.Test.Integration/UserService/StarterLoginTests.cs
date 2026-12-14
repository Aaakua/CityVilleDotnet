using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.UserService;

public class StarterLoginTests(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Theory]
    [InlineData("fresh", false)]
    [InlineData("unrelated", false)]
    [InlineData("other-lot", false)]
    [InlineData("placed", true)]
    [InlineData("building", true)]
    [InlineData("finished", true)]
    public async Task RepeatedLoginPreservesTheStarterLotAndOnlyResumesTheGuidedHouse(string step, bool resume)
    {
        var ct = TestContext.Current.CancellationToken;
        var home = Faker.WorldObject("res_ritahouse", BuildingClassType.Residence, worldFlatId: 43, x: 7, y: 33);
        var world = Faker.World(worldName: "", population: 30, objects: [home]);
        var player = Faker.Player(world: world);
        var balance = player.Gold;
        var xp = player.Xp;
        if (step != "fresh")
        {
            var lot = Faker.WorldObject(step == "unrelated" ? "deco_tree" : "res_cottage3",
                step == "unrelated" ? BuildingClassType.Decoration : BuildingClassType.Residence,
                tempId: 16777217, x: step == "other-lot" ? -10 : -11, y: 25, worldFlatId: 56);
            if (step is "placed" or "building")
            {
                lot.SetAsConstructionSite("construction_3x3_4stage", 4);
                if (step == "building") lot.AddConstructionStage();
            }
            world.AddBuilding(lot);
        }
        await Context.AddAsync(player, ct);
        await Context.SaveChangesAsync(ct);
        for (var i = 0; i < 2; i++)
        {
            Context.ChangeTracker.Clear();
            var result = await new InitUser(Context).HandlePacket([], player.Id, ct);
            Assert.Equal(0, result["errorType"]);
            var data = Assert.IsType<ASObject>(result["data"]);
            var info = Assert.IsType<ASObject>(data["userInfo"]);
            Assert.Equal(!resume, info["is_new"]);
            Assert.Equal(resume, Assert.IsType<ASObject>(result["metadata"]).ContainsKey("QuestComponent"));
            Context.ChangeTracker.Clear();
            var saved = await Context.Set<Player>().AsSplitQuery().Include(p => p.Worlds).ThenInclude(w => w.Objects)
                .Include(p => p.Quests).Include(p => p.Flags).SingleAsync(p => p.Id == player.Id, ct);
            Assert.True(saved.IsNew);
            Assert.DoesNotContain(saved.Flags, f => f.Name == "completed_tutorial");
            Assert.Contains(saved.Quests, q => q.Name == "q_rename_city" && q.QuestType == QuestType.Active && q.Progress[0] == 0);
            Assert.Equal(balance, saved.Gold);
            Assert.Equal(xp, saved.Xp);
            Assert.Equal(step is "finished" or "other-lot" ? 40 : 20, saved.GetWorld().Population);
            Assert.Equal(step == "fresh" ? 1 : 2, saved.GetWorld().Objects.Count);
            Assert.All(saved.GetWorld().Objects, o => Assert.Equal(-1, o.TempId));
            if (step == "building") Assert.Equal(1, saved.GetWorld().Objects.Single(o => o.WorldFlatId == 56).Stage);
        }
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void DeletedOrCompletedLotsNeverResume(bool deleted, bool completed)
    {
        var lot = Faker.WorldObject("res_cottage3", BuildingClassType.Residence, deleted: deleted, x: -11, y: 25);
        var player = Faker.Player(world: Faker.World(objects: [lot]));
        if (completed) player.CompleteTutorial();
        Assert.False(InitUser.CanResumeStarterLot(player));
    }
}
