using CityVilleDotnet.Api.Data;
using CityVilleDotnet.Common.Settings.QuestSettings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Test.Integration;

public sealed class NativeQuestDiagnosticTests
{
    private static QuestItem Definition(string name,string? next=null)=>new(){
        Name=name,SpawnsFrom="_manual",Visible="true",RequiredLevel=10,
        Tasks=new TasksContainer{Tasks=[new QuestTask{Action="harvestItemByName",Type="theater",Total="3"}]},
        Sequels=next is null?null:new SequelsContainer{Sequels=[new Sequel{Name=next}]}
    };
    [Fact]
    public void ReadsSavedProgressAndMissingSequelWithoutMutation()
    {
        var quest=new Quest("governor_test",[2],[0],QuestType.Active);
        var d=Assert.Single(NativeQuestDiagnostic.From([Definition(quest.Name,"missing")],[quest]));
        Assert.Equal("Active",d.Status);
        Assert.Equal(2,Assert.Single(d.Tasks).Progress);
        Assert.Equal("3",d.Tasks[0].Total);
        Assert.Equal("missing",Assert.Single(d.MissingSequels));
        Assert.Equal(2,quest.Progress[0]);
        Assert.Equal(QuestType.Active,quest.QuestType);
    }
    [Fact]
    public void DistinguishesUnstartedMissingAndDuplicateRecords()
    {
        var duplicate=Quest.Create("governor_duplicate",1,QuestType.Active);
        var records=NativeQuestDiagnostic.From([Definition("governor_duplicate"),Definition("theater_unstarted")],
            [duplicate,Quest.Create(duplicate.Name,1,QuestType.Completed),Quest.Create("vampire_unknown",1,QuestType.Active)]);
        Assert.Equal("ambiguous",records.Single(r=>r.Name==duplicate.Name).Status);
        Assert.Null(records.Single(r=>r.Name==duplicate.Name).Tasks[0].Progress);
        Assert.Equal("not-started",records.Single(r=>r.Name=="theater_unstarted").Status);
        Assert.Equal("missing-definition",records.Single(r=>r.Name=="vampire_unknown").Status);
    }
    [Fact]
    public void ShortSavedArraysAreReportedWithoutResizing()
    {
        var quest=Quest.Create("governor_short",0,QuestType.Active);
        var d=Assert.Single(NativeQuestDiagnostic.From([Definition(quest.Name)],[quest]));
        Assert.Null(d.Tasks[0].Progress);
        Assert.Empty(quest.Progress);
    }
}
