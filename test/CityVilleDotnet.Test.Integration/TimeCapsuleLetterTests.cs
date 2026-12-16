using CityVilleDotnet.Api.Data;
using System.Text;
using System.Xml.Linq;

namespace CityVilleDotnet.Test.Integration;

public class TimeCapsuleLetterTests
{
    private const string Quest = """
        <quests><quest name="q_time_capsule2" spawns_from="q_pigeon4">
          <customDialogs><epilogueDialog className="QuestLetterDialog" letterText="q_time_capsule2_letterText"
            imageUrl="assets/timecapsule/dialog_timecapsule_letter.png" button="OkButton"/></customDialogs>
          <tasks><task total="4"/></tasks>
        </quest></quests>
        """;

    [Fact]
    public void LocalizedLetterReplacesOnlyThePrintedPicture()
    {
        var after = TimeCapsuleLetter.BindBackground(Encoding.UTF8.GetBytes(Quest));
        var doc = XDocument.Load(new MemoryStream(after));
        var expected = XDocument.Parse(Quest);
        expected.Descendants("epilogueDialog").Single().SetAttributeValue("imageUrl", TimeCapsuleLetter.Blank);
        Assert.True(XNode.DeepEquals(expected, doc));
        Assert.Same(after, TimeCapsuleLetter.BindBackground(after));
    }

    [Theory]
    [InlineData("q_time_capsule2\"", "q_time_capsule1\"")]
    [InlineData("QuestLetterDialog", "QuestPictureDialog")]
    [InlineData("q_time_capsule2_letterText", "otherText")]
    [InlineData("letter.png", "recovered.png")]
    public void OtherDialogsKeepTheirPictures(string find, string replace)
    {
        var bytes = Encoding.UTF8.GetBytes(Quest.Replace(find, replace));
        Assert.Same(bytes, TimeCapsuleLetter.BindBackground(bytes));
    }
}
