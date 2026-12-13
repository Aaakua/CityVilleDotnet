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
}
