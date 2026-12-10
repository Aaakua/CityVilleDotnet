using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.InventoryItem;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.Quest;

[Collection("Domain")]
public class PlayerGlassFactoryQuestTest
{
    [Fact]
    public void RealCompletedWingAndOwnedTongsAreRecognizedButFakeItemsAreNot()
    {
        var faker = new Faker();
        var wing = faker.WorldObject(itemName: "glass_factory_wing_1");
        var player = faker.Player();
        player.AddWorld(faker.World(objects: [wing], type: WorldType.Downtown));
        player.SwitchWorld(WorldType.Downtown);
        var quest = faker.Quest(name: "q_dtwn_glassfactory_1", length: 4);
        player.Quests.Add(quest);
        player.InventoryItems.Add(faker.InventoryItem(itemName: "glass_part_tong", amount: 4));
        player.InventoryItems.Add(faker.InventoryItem(itemName: "glass_part_tong_fake", amount: 99));
        player.RefreshGlassFactoryObjectives();
        quest.Progress.Should().Equal(0, 1, 4, 0);
        player.HandleQuestsProgress("");
        quest.Progress.Should().Equal(0, 1, 4, 0);
        player.CountInventoryItem("glass_part_tong").Should().Be(4);
    }

    [Fact]
    public void UnfinishedWingDoesNotSatisfyConstructionTask()
    {
        var faker = new Faker();
        var wing = faker.WorldObject(itemName: "glass_factory_wing_1", className: BuildingClassType.ConstructionSite);
        var player = faker.Player();
        player.AddWorld(faker.World(objects: [wing], type: WorldType.Downtown));
        player.SwitchWorld(WorldType.Downtown);
        var quest = faker.Quest(name: "q_dtwn_glassfactory_1", length: 4);
        player.Quests.Add(quest);
        player.RefreshGlassFactoryObjectives();
        quest.Progress.Should().Equal(0, 0, 0, 0);
    }

    [Fact]
    public void PartialWorldDoesNotEraseExistingDecorationsOrDowntownAppraisal()
    {
        var faker = new Faker();
        var player = faker.Player(world: faker.World());
        var quest = faker.Quest(name: "q_dtwn_glassfactory_2", length: 4);
        player.Quests.Add(quest);
        quest.Progress[1] = 2;
        quest.Progress[3] = 11000;
        player.HandleQuestsProgress("");
        quest.Progress.Should().Equal(0, 2, 0, 11000);
        player.RefreshGlassFactoryObjectives();
        quest.Progress.Should().Equal(0, 2, 0, 11000);
    }
    [Fact]
    public void CommunityWingCountsInDowntownButNotFromMainOrConstructionSite()
    {
        var faker = new Faker();
        var wing = faker.WorldObject(itemName: "glass_factory_wing_3");
        var community = faker.WorldObject(itemName: "mun_glass_art_museum");
        var player = faker.Player();
        player.AddWorld(faker.World(objects: [wing, community], type: WorldType.Downtown));
        var quest = faker.Quest(name: "q_factory_municipal_1", length: 4);
        player.Quests.Add(quest);
        player.RefreshGlassFactoryObjectives();
        quest.Progress.Should().Equal(0, 0, 0, 0);
        player.SwitchWorld(WorldType.Downtown);
        player.RefreshGlassFactoryObjectives();
        quest.Progress.Should().Equal(0, 1, 1, 0);
        player.SwitchWorld(WorldType.Main);
        player.HandleQuestsProgress("");
        player.RefreshGlassFactoryObjectives();
        quest.Progress.Should().Equal(0, 1, 1, 0);
    }

    [Fact]
    public void UnfinishedCommunityWingDoesNotAdvanceAndPopulationIsNotInvented()
    {
        var faker = new Faker();
        var wing = faker.WorldObject(itemName: "glass_factory_wing_3", className: BuildingClassType.ConstructionSite);
        var player = faker.Player();
        player.AddWorld(faker.World(objects: [wing], type: WorldType.Downtown));
        player.SwitchWorld(WorldType.Downtown);
        var quest = faker.Quest(name: "q_factory_municipal_1", length: 4);
        player.Quests.Add(quest);
        player.RefreshGlassFactoryObjectives();
        quest.Progress.Should().Equal(0, 0, 0, 0);
    }
}
