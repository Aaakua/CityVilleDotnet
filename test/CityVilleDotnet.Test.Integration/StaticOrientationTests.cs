using CityVilleDotnet.Api.Data;
using Microsoft.Extensions.Logging.Abstractions;
using System.Xml.Linq;

namespace CityVilleDotnet.Test.Integration;

public sealed class StaticOrientationTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "cv-orient-" + Guid.NewGuid().ToString("N"));
    private const string Donor = "<image name='static' direction='SE' width='180' height='118'><image type='building' url='assets/test/house_SE.png' offsetX='3' offsetY='4' hotX='5' hotY='6'/></image>";
    private const string Missing = "<image name='static' direction='SW' width='200' height='140'><image type='building' url='assets/test/house_SW.png' offsetX='20' offsetY='22'/></image>";

    public StaticOrientationTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "assets", "test"));
        File.WriteAllBytes(Path.Combine(_root, "assets", "test", "house_SE.png"), [1]);
    }

    private XElement Build(string groups)
    {
        var original = "<gameSettings><items><item name='test_house'><sizeX>4</sizeX><sizeY>4</sizeY><cost>100</cost><upgrade name='test_house_2'/>" + groups + "</item></items></gameSettings>";
        var path = Path.Combine(_root, "gameSettings.xml");
        File.WriteAllText(path, original);
        var result = CompatibleGameSettings.Build(_root, NullLogger.Instance);
        Assert.Equal(original, File.ReadAllText(path));
        return XDocument.Parse(System.Text.Encoding.UTF8.GetString(result).TrimStart('\uFEFF')).Descendants("item").Single();
    }

    [Fact]
    public void MissingOrientation_CopiesGeometryButKeepsDirectionAndGameplay()
    {
        var item = Build(Donor + Missing);
        var repaired = item.Elements("image").Single(x => (string?)x.Attribute("direction") == "SW");
        var expected = XElement.Parse(Donor);
        expected.SetAttributeValue("direction", "SW");
        Assert.True(XNode.DeepEquals(expected, repaired));
        Assert.Equal("4", item.Element("sizeX")!.Value);
        Assert.Equal("4", item.Element("sizeY")!.Value);
        Assert.Equal("100", item.Element("cost")!.Value);
        Assert.Equal("test_house_2", (string?)item.Element("upgrade")!.Attribute("name"));
        Assert.True(XNode.DeepEquals(XElement.Parse(Donor), item.Elements("image").First()));
    }

    [Fact]
    public void OriginalOrientation_IsNeverReplaced()
    {
        File.WriteAllBytes(Path.Combine(_root, "assets", "test", "house_SW.png"), [2]);
        var item = Build(Donor + Missing);
        Assert.True(XNode.DeepEquals(XElement.Parse(Missing), item.Elements("image").Last()));
    }

    [Fact]
    public void MultiLayerTarget_IsNotReplaced()
    {
        var composite = Missing.Replace("</image>", "<image type='shadow' url='assets/test/shadow.png'/></image>");
        var item = Build(Donor + composite);
        Assert.True(XNode.DeepEquals(XElement.Parse(composite), item.Elements("image").Last()));
    }

    [Fact]
    public void DifferentAssetDirectory_IsNotUsed()
    {
        var unrelated = Missing.Replace("assets/test/", "assets/other/");
        var item = Build(Donor + unrelated);
        Assert.True(XNode.DeepEquals(XElement.Parse(unrelated), item.Elements("image").Last()));
    }

    [Fact]
    public void MissingAllOrientations_AreLeftUnchanged()
    {
        File.Delete(Path.Combine(_root, "assets", "test", "house_SE.png"));
        var item = Build(Donor + Missing);
        Assert.True(XNode.DeepEquals(XElement.Parse(Missing), item.Elements("image").Last()));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
