using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.Quest;

[Collection("Domain")]
public class PlayerStreakSupplyTest
{
    [Fact]
    public void UpgradedItemCreditsBaseAndExactQuestOncePerSupplyAndKeepsCount()
    {
        var faker = new Faker();
        var obj = faker.WorldObject(itemName: "test_bus_2");
        var player = faker.Player(world: faker.World(objects: [obj]));
        var quest = faker.Quest(name: "qm_test_streak_upgrade", length: 4);
        player.Quests.Add(quest);
        obj.Supply(9, [1, 1, 1], 9);
        player.RecordStreakSupply(obj);
        quest.Progress.Should().Equal(1, 1, 0, 0);
        player.HandleQuestsProgress("");
        quest.Progress.Should().Equal(1, 1, 0, 0);
        obj.Supply(9, [1, 1, 1], 9);
        player.RecordStreakSupply(obj);
        player.HandleQuestsProgress("");
        quest.Progress.Should().Equal(2, 2, 0, 1);
    }

    [Fact]
    public void BaseDoesNotCreditUpgradeSpecificQuest()
    {
        var faker = new Faker();
        var obj = faker.WorldObject(itemName: "test_bus");
        var player = faker.Player(world: faker.World(objects: [obj]));
        var quest = faker.Quest(name: "qm_test_streak_upgrade", length: 4);
        player.Quests.Add(quest);
        obj.Supply(9, [1, 1, 1], 9);
        player.RecordStreakSupply(obj);
        quest.Progress.Should().Equal(1, 0, 0, 0);
    }
}
