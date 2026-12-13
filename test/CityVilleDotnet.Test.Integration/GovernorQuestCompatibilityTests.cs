using System.Text;
using System.Xml.Linq;
using CityVilleDotnet.Common.Settings;

namespace CityVilleDotnet.Test.Integration;

public sealed class GovernorQuestCompatibilityTests
{
    private static byte[] Fixture(string target=GovernorQuestCompatibility.Wrong,string parent=GovernorQuestCompatibility.Third)=>
        Encoding.UTF8.GetBytes($"<quests><quest name='{GovernorQuestCompatibility.Third}'><tasks><task action='neighborVisit' total='25'/></tasks><sequels><sequel name='{target}'/></sequels></quest><quest name='{GovernorQuestCompatibility.Fourth}' spawns_from='{parent}'><tasks><task action='harvestByClass' type='Residence' total='50'/></tasks></quest><quest name='{GovernorQuestCompatibility.Wrong}'/></quests>");
    [Fact]
    public void RepairsOnlyAuditedEdgeAndRetainsOriginalTasks()
    {
        var bytes=Fixture();
        var result=GovernorQuestCompatibility.Normalize(bytes);
        using var stream=new MemoryStream(result);
        var xml=XDocument.Load(stream);
        Assert.Equal(GovernorQuestCompatibility.Fourth,(string?)xml.Descendants("sequel").Single().Attribute("name"));
        Assert.Equal(new[]{"25","50"},xml.Descendants("task").Select(t=>(string)t.Attribute("total")!).ToArray());
        Assert.Same(result,GovernorQuestCompatibility.Normalize(result));
        Assert.Contains(GovernorQuestCompatibility.Wrong,Encoding.UTF8.GetString(bytes));
    }
    [Theory]
    [InlineData("other","q_governor_run_act2_vampire_3")]
    [InlineData("q_governor_run_act2_student_4","other")]
    public void LeavesUnrecognizedGraphsUntouched(string target,string parent)
    {
        var bytes=Fixture(target,parent);
        Assert.Same(bytes,GovernorQuestCompatibility.Normalize(bytes));
    }
    [Fact]
    public void DuplicateDefinitionsAreNotRewritten()
    {
        var xml=Encoding.UTF8.GetString(Fixture()).Replace("</quests>",$"<quest name='{GovernorQuestCompatibility.Third}'/></quests>");
        var bytes=Encoding.UTF8.GetBytes(xml);
        Assert.Same(bytes,GovernorQuestCompatibility.Normalize(bytes));
    }
}
