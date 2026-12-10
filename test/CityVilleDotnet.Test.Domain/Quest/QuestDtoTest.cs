using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Test.Domain.Fixtures;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Domain.Quest;

[Collection("Domain")]
public class QuestDtoTest
{
    private static readonly DateTimeOffset StartTime = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Quest_ToDto_ActivatedTime_IsCreationTimeInSeconds()
    {
        ServerUtils.TimeProvider = new FakeTimeProvider(StartTime);
        var faker = new Faker();
        var quest = faker.Quest();

        quest.ToDto(faker.Player()).ActivatedTime.Should().Be(StartTime.ToUnixTimeSeconds());
    }

    [Fact]
    public void Quest_ToDto_StartedLessThanTenSecondsAgo_IsNew()
    {
        var time = new FakeTimeProvider(StartTime);
        ServerUtils.TimeProvider = time;
        var faker = new Faker();
        var quest = faker.Quest();

        time.Advance(TimeSpan.FromSeconds(9));

        quest.ToDto(faker.Player()).IsNew.Should().BeTrue();
    }

    [Fact]
    public void Quest_ToDto_StartedMoreThanTenSecondsAgo_IsNotNew()
    {
        var time = new FakeTimeProvider(StartTime);
        ServerUtils.TimeProvider = time;
        var faker = new Faker();
        var quest = faker.Quest();

        time.Advance(TimeSpan.FromSeconds(11));

        quest.ToDto(faker.Player()).IsNew.Should().BeFalse();
    }

    [Fact]
    public void Quest_ToQuestComponent_OnlySendsActiveQuests()
    {
        var faker = new Faker();
        var active = faker.Quest(questType: QuestType.Active);
        var player = faker.Player();
        
        player.Quests.Clear();
        player.Quests.AddRange([active, faker.Quest(questType: QuestType.Completed), faker.Quest(questType: QuestType.Pending)]);

        var component = player.ToQuestComponent();

        component.Should().ContainSingle().Which.Name.Should().Be(active.Name);
    }

    [Fact]
    public void Quest_ToDto_RepairsShortCounters()
    {
        var faker = new Faker();
        var quest = faker.Quest(name: "qm_test_quest", length: 1);
        quest.Progress[0] = 1;

        var dto = quest.ToDto(faker.Player());

        dto.Progress.Should().Equal(1, 0, 0);
        dto.Purchased.Should().Equal(0, 0, 0);
    }

    [Fact]
    public void Quest_ToDto_ReportsExpiredState()
    {
        var faker = new Faker();
        var quest = faker.Quest(questType: QuestType.Expired);
        quest.ToDto(faker.Player()).Expired.Should().BeTrue();
    }

    [Theory]
    [InlineData(QuestType.Active, 0)]
    [InlineData(QuestType.Expired, 0)]
    [InlineData(QuestType.Completed, 1)]
    public void Quest_Dependency_RequiresCompletedState(QuestType state, int expected)
    {
        var faker = new Faker();
        var player = faker.Player();
        var dependent = faker.Quest(name: "qm_test_dependency", length: 1);
        player.Quests.Add(dependent);
        player.Quests.Add(faker.Quest(name: "qm_test_quest", length: 3, questType: state));

        player.HandleQuestsProgress("");

        dependent.Progress[0].Should().Be(expected);
    }
}
