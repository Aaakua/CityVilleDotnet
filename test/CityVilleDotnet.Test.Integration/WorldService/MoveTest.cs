using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class MoveTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task Move_ValidRequest_UpdatesBuildingPosition()
    {
        var building = Faker.WorldObject(x: 10, y: 20, direction: 0);
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Move(Context);
        var request = new MoveRequest
        {
            Building = new MoveBuildingRequest
            {
                Position = new PerformActionPositionRequest { X = 30, Y = 40, Z = 0 },
                Direction = 2,
                Id = building.WorldFlatId
            }
        };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var updatedObj = await Context.Set<WorldObject>().FirstAsync(x => x.Id == building.Id, TestContext.Current.CancellationToken);
        updatedObj.X.Should().Be(30);
        updatedObj.Y.Should().Be(40);
        updatedObj.Direction.Should().Be(2);
    }

    [Fact]
    public async Task Move_UnrelatedBuilding_PreservesWorldCountAndUpdatesMoveQuest()
    {
        var moving = Faker.WorldObject(itemName: "test_island_house", x: 10, y: 20, worldFlatId: 1);
        var a = Faker.WorldObject(itemName: "mun_townhall", x: 1, y: 2, worldFlatId: 2);
        var b = Faker.WorldObject(itemName: "mun_townhall", x: 3, y: 4, worldFlatId: 3);
        var player = Faker.Player(world: Faker.World(objects: [moving, a, b]));
        var countQuest = Quest.Create("qm_test_quest", 3, QuestType.Active);
        countQuest.Progress[2] = 2;
        player.Quests.Add(countQuest);
        player.Quests.Add(Quest.Create("qm_test_move_island", 1, QuestType.Active));
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new Move(Context).HandlePacket(new MoveRequest
        {
            Building = new MoveBuildingRequest
            {
                Id = 1, Direction = 2,
                Position = new PerformActionPositionRequest { X = 30, Y = 40, Z = 0 }
            }
        }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(p => p.Quests)
            .Include(p => p.Worlds).ThenInclude(w => w.Objects)
            .FirstAsync(p => p.Id == player.Id, TestContext.Current.CancellationToken);
        saved.Quests.Single(q => q.Name == "qm_test_quest").Progress[2].Should().Be(2);
        saved.Quests.Single(q => q.Name == "qm_test_move_island").Progress[0].Should().Be(1);
        saved.GetWorld().Objects.Should().HaveCount(3);
        saved.GetWorld().GetBuildingById(1)!.X.Should().Be(30);
    }

    [Fact]
    public async Task Move_BuildingNotFound_ThrowsForceReload()
    {
        var building = Faker.WorldObject(x: 10, y: 20, direction: 0);
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Move(Context);
        var request = new MoveRequest
        {
            Building = new MoveBuildingRequest
            {
                Position = new PerformActionPositionRequest { X = 30, Y = 40, Z = 0 },
                Direction = 0,
                Id = 0
            }
        };

        var act = () => handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<DomainException>()).Which.Reason.Should().Be(GameErrorType.ForceReload);
    }
}