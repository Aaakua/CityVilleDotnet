using CityVilleDotnet.Api.Data;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;
using System.Xml.Linq;

namespace CityVilleDotnet.Test.Integration;

public sealed class AtlasCompatibilityTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "cv-atlas-" + Guid.NewGuid().ToString("N"));
    private const string Missing = "assets/test/house_SW_20x20.png";
    private const string Donor = "assets/test/house_SW_21x20.png";

    public AtlasCompatibilityTests() => Directory.CreateDirectory(Path.Combine(_root, "assets", "test"));

    private void WritePng(string path, int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.Transparent);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(Path.Combine(_root, path), data.ToArray());
    }

    private XElement Build(string extra = "")
    {
        var original = $"<gameSettings><items><item name='test_house'><cost>100</cost><image className='AnimatedBitmap' frameWidth='20' frameHeight='20' numFrames='4'><asset url='{Missing}'/>{extra}</image></item></items></gameSettings>";
        var path = Path.Combine(_root, "gameSettings.xml");
        File.WriteAllText(path, original);
        var result = CompatibleGameSettings.Build(_root, NullLogger.Instance);
        Assert.Equal(original, File.ReadAllText(path));
        var item = XDocument.Parse(System.Text.Encoding.UTF8.GetString(result).TrimStart('\uFEFF')).Descendants("item").Single();
        Assert.Equal("100", item.Element("cost")!.Value);
        return item.Element("image")!;
    }

    private static void AssertUnchanged(XElement image)
    {
        Assert.Equal(Missing, (string?)image.Element("asset")!.Attribute("url"));
        Assert.Equal("20", (string?)image.Attribute("frameWidth"));
        Assert.Equal("20", (string?)image.Attribute("frameHeight"));
        Assert.Equal("4", (string?)image.Attribute("numFrames"));
    }

    [Fact]
    public void ValidAtlas_UpdatesOnlyFrameGeometry()
    {
        WritePng(Donor, 42, 40);
        var image = Build();
        Assert.Equal(Donor, (string?)image.Element("asset")!.Attribute("url"));
        Assert.Equal("21", (string?)image.Attribute("frameWidth"));
        Assert.Equal("20", (string?)image.Attribute("frameHeight"));
        Assert.Equal("4", (string?)image.Attribute("numFrames"));
    }

    [Fact]
    public void TruncatedAtlas_IsSkipped()
    {
        WritePng(Donor, 42, 40);
        var path = Path.Combine(_root, Donor);
        File.WriteAllBytes(path, File.ReadAllBytes(path)[..24]);
        AssertUnchanged(Build());
    }

    [Fact]
    public void InvalidIhdr_IsSkipped()
    {
        WritePng(Donor, 42, 40);
        var path = Path.Combine(_root, Donor);
        var bytes = File.ReadAllBytes(path);
        bytes[12] = 0;
        File.WriteAllBytes(path, bytes);
        AssertUnchanged(Build());
    }

    [Fact]
    public void InsufficientFrameCapacity_IsSkipped()
    {
        WritePng(Donor, 21, 40);
        AssertUnchanged(Build());
    }

    [Fact]
    public void NonDivisibleAtlas_IsSkipped()
    {
        WritePng(Donor, 43, 40);
        AssertUnchanged(Build());
    }

    [Fact]
    public void MultipleQualityAssets_AreNotChangedIndependently()
    {
        WritePng(Donor, 42, 40);
        AssertUnchanged(Build("<asset url='assets/test/house_low.png'/>"));
    }

    [Fact]
    public void OriginalAtlas_HasPriority()
    {
        WritePng(Missing, 40, 40);
        WritePng(Donor, 42, 40);
        AssertUnchanged(Build());
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
