using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using FluorineFx;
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

        quest.ToDto().ActivatedTime.Should().Be(StartTime.ToUnixTimeSeconds());
    }

    [Fact]
    public void Quest_ToDto_StartedLessThanTenSecondsAgo_IsNew()
    {
        var time = new FakeTimeProvider(StartTime);
        ServerUtils.TimeProvider = time;
        var faker = new Faker();
        var quest = faker.Quest();

        time.Advance(TimeSpan.FromSeconds(9));

        quest.ToDto().IsNew.Should().BeTrue();
    }

    [Fact]
    public void Quest_ToDto_StartedMoreThanTenSecondsAgo_IsNotNew()
    {
        var time = new FakeTimeProvider(StartTime);
        ServerUtils.TimeProvider = time;
        var faker = new Faker();
        var quest = faker.Quest();

        time.Advance(TimeSpan.FromSeconds(11));

        quest.ToDto().IsNew.Should().BeFalse();
    }

    [Fact]
    public void Quest_ToQuestComponent_OnlySendsActiveQuests()
    {
        var faker = new Faker();
        var active = faker.Quest(questType: QuestType.Active);
        var quests = new[] { active, faker.Quest(questType: QuestType.Completed), faker.Quest(questType: QuestType.Pending) }.ToList();

        var component = quests.ToQuestComponent();

        component.Should().ContainSingle().Which.Name.Should().Be(active.Name);
    }

    [Fact]
    public void UserDto_CompletedLegacyDuplicate_IsNotInAnyActiveQuestPayload()
    {
        var faker = new Faker();
        var player = faker.Player(world: faker.World(objects: []));
        var done = faker.Quest(name: "qm_test_quest", questType: QuestType.Completed);
        var stale = faker.Quest(name: done.Name);
        stale.SetOrder(1, QuestLocation.Sidebar);
        var active = faker.Quest(name: "qm_visitor_center", length: 2);
        active.SetOrder(2, QuestLocation.Sidebar);
        // Player's constructor grants the original rename-city quest. Keep it in
        // the regression: filtering a stale duplicate must not hide legitimate quests.
        var starter = player.Quests.Single(q => q.Name == "q_rename_city");
        starter.SetOrder(0, QuestLocation.Sidebar);
        player.Quests.AddRange([done, stale, active]);
        var info = player.ToDto().UserInfo;
        info.CompletedQuests.Should().ContainSingle(x => x == done.Name);
        info.Player.ActiveQuests.Select(q => q.Name).Should().BeEquivalentTo(new[] { starter.Name, active.Name });
        player.Quests.ToQuestComponent().Select(q => q.Name).Should().BeEquivalentTo(new[] { starter.Name, active.Name });
        var summary = (ASObject)info.WorldSummary.Values.Single();
        ((List<string>)summary["savedQuestSequence"]).Should().Equal(starter.Name, active.Name);
        ((List<string>)summary["questManagerQuests"]).Should().NotContain(done.Name);
        ((List<string>)summary["hiddenQuests"]).Should().NotContain(done.Name);
        player.Quests.Should().Contain(stale);
        stale.QuestType.Should().Be(QuestType.Active);
    }

}
