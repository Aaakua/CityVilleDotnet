using CityVilleDotnet.Api.Data;
using CityVilleDotnet.Common.Settings.QuestSettings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using System.Text;

namespace CityVilleDotnet.Test.Integration;

public sealed class NativeGovernorSagaCatalogTests
{
    private static byte[] Xml(string group="<questGroup name='g'><quest>a</quest><quest>b</quest></questGroup>")=>Encoding.UTF8.GetBytes("<settings><sagas><saga name='GovernorSaga'><rewards><reward type='item' value='statue'/><reward type='coupon' value='statue'/></rewards><act name='act1'><questGroup name='g'/><rewards><reward type='item' value='landmark'/></rewards></act></saga><saga name='Intl2013Saga'/></sagas><questGroups>"+group+"</questGroups></settings>");
    private static QuestItem D(string name,string? next=null)=>new(){Name=name,SpawnsFrom="noparent",Tasks=new TasksContainer{Tasks=[]},Sequels=next is null?null:new SequelsContainer{Sequels=[new Sequel{Name=next}]}};
    [Fact]
    public void ReportsWrongSequelAndOriginalRewardsWithoutGrantingThem()
    {
        var catalog=NativeGovernorSagaCatalog.Read(Xml())!;
        var result=catalog.Inspect([D("a","student"),D("b")],[Quest.Create("a",0,QuestType.Completed)]);
        Assert.Equal("GovernorSaga",result.Name);
        Assert.Equal(2,result.Rewards.Length);
        var group=Assert.Single(Assert.Single(result.Acts).Groups);
        Assert.Equal(1,group.Completed);
        Assert.True(group.Quests[0].LinkMismatch);
        Assert.Equal("b",group.Quests[0].ExpectedNext);
        Assert.Equal("not-started",group.Quests[1].Status);
    }
    [Fact]
    public void DuplicateSavedRowsAndMissingDefinitionsAreNotCountedAsCompleted()
    {
        var g=NativeGovernorSagaCatalog.Read(Xml())!.Inspect([D("a","b")],
            [Quest.Create("a",0,QuestType.Completed),Quest.Create("a",0,QuestType.Completed)]).Acts[0].Groups[0];
        Assert.Equal(0,g.Completed);
        Assert.Equal("ambiguous",g.Quests[0].Status);
        Assert.Equal("missing-definition",g.Quests[1].Status);
        Assert.False(g.Quests[0].LinkMismatch);
    }
    [Theory]
    [InlineData("","missing-group")]
    [InlineData("<questGroup name='g'/><questGroup name='g'/>","ambiguous-group")]
    [InlineData("<questGroup name='g'><quest>a</quest><quest>a</quest></questGroup>","invalid-group")]
    public void InvalidGroupsAreReportedRatherThanInvented(string xml,string status)
    {
        var group=NativeGovernorSagaCatalog.Read(Xml(xml))!.Inspect([],[]).Acts[0].Groups[0];
        Assert.Equal(status,group.Status);Assert.Empty(group.Quests);
    }

    [Fact]
    public void DetectsGapAndDeclaredPredecessorMismatchWithoutUnlockingAnything()
    {
        var a=D("a","b");var b=D("b");
        var saved=Quest.Create("b",0,QuestType.Completed);
        var group=NativeGovernorSagaCatalog.Read(Xml())!.Inspect([a,b],[saved]).Acts[0].Groups[0];
        Assert.Equal("a",group.FirstUnresolved);
        Assert.Equal(1,group.CompletedAfterGap);
        Assert.Equal("Completed",group.Quests[0].NextStatus);
        Assert.Equal("a",group.Quests[1].ExpectedPrevious);
        Assert.True(group.Quests[1].ParentMismatch);
        Assert.Equal(QuestType.Completed,saved.QuestType);
    }

    [Fact]
    public void DiagnosesDuplicateMissingAmbiguousAndSelfLinks()
    {
        var a=new QuestItem{Name="a",SpawnsFrom="noparent",Tasks=new TasksContainer{Tasks=[]},
            Sequels=new SequelsContainer{Sequels=[new Sequel{Name="a"},new Sequel{Name="b"},new Sequel{Name="b"},new Sequel{Name="missing"}]}};
        var g=NativeGovernorSagaCatalog.Read(Xml())!.Inspect([a,D("b"),D("b")],[]).Acts[0].Groups[0];
        Assert.Equal("ambiguous",g.Quests[0].NextStatus);
        Assert.Equal("missing",Assert.Single(g.Quests[0].MissingLinks));
        Assert.Equal("b",Assert.Single(g.Quests[0].AmbiguousLinks));
        Assert.True(g.Quests[0].DuplicateLinks);
        Assert.True(g.Quests[0].SelfLink);
        Assert.False(g.Quests[0].LinkMismatch);
    }

    [Fact]
    public void CompletedGroupHasNoUnresolvedQuestOrGap()
    {
        var group=NativeGovernorSagaCatalog.Read(Xml())!.Inspect([D("a","b"),D("b")],
            [Quest.Create("a",0,QuestType.Completed),Quest.Create("b",0,QuestType.Completed)]).Acts[0].Groups[0];
        Assert.Equal(2,group.Completed);
        Assert.Null(group.FirstUnresolved);
        Assert.Equal(0,group.CompletedAfterGap);
    }

    [Fact]
    public void RepeatedGroupMembershipIsReported()
    {
        var xml=Encoding.UTF8.GetBytes("<settings><sagas><saga name='GovernorSaga'><act name='act'><questGroup name='g'/><questGroup name='h'/></act></saga></sagas><questGroups><questGroup name='g'><quest>a</quest></questGroup><questGroup name='h'><quest>a</quest></questGroup></questGroups></settings>");
        var result=NativeGovernorSagaCatalog.Read(xml)!.Inspect([D("a")],[]);
        Assert.All(result.Acts[0].Groups,g=>Assert.True(Assert.Single(g.Quests).RepeatedAcrossGroups));
    }
}
