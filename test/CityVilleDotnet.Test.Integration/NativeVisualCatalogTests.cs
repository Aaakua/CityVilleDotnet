using CityVilleDotnet.Api.Data;
using System.Text;

namespace CityVilleDotnet.Test.Integration;

public sealed class NativeVisualCatalogTests
{
    private const string Xml = """
        <settings><items><item name="house" extends="base"><sizeX>2</sizeX><sizeY>3</sizeY>
          <image name="static" direction="SW" width="120" height="90">
            <image url="assets/house/base.png" offsetX="-10" hotY="4"/>
            <image className="AnimatedBitmap" numFrames="12" frameWidth="10" frameHeight="20"><asset url="assets/house/atlas.png"/></image>
            <image url="https://example.test/a.png"/>
            <image url="assets/../secret.png"/>
            <image url="assets/%2e%2e/secret.png"/>
          </image>
          <image name="construction" direction="SE"><image url="assets/house/build.png"/></image>
        </item><item name="other"><image name="static"><image url="assets/other.png"/></image></item></items>
        <themes><theme><items><item name="house"><image name="static"><image url="assets/night.png"/></image></item></items></theme></themes></settings>
        """;

    [Fact]
    public void PreservesOrderedGroupsRawAnchorsAndAtlasMetadataWithoutInventingInheritance()
    {
        var catalog=NativeVisualCatalog.Read(Encoding.UTF8.GetBytes(Xml));
        var item=Assert.Single(catalog.ForItems(["house","house","absent"]));
        Assert.Equal("base",item.Extends);
        Assert.Equal("2",item.SizeX);
        Assert.Equal("3",item.SizeY);
        Assert.Equal(new[]{"static","construction"},item.Groups.Select(g=>g.Name));
        var group=item.Groups[0];
        Assert.Equal("SW",group.Direction);
        Assert.Equal("120",group.Width);
        Assert.Equal("-10",group.Layers[0].OffsetX);
        Assert.Equal("4",group.Layers[0].HotY);
        Assert.Equal("assets/house/base.png",Assert.Single(group.Layers[0].Assets));
        Assert.Equal("12",group.Layers[1].NumFrames);
        Assert.Equal("10",group.Layers[1].FrameWidth);
        Assert.Equal("assets/house/atlas.png",Assert.Single(group.Layers[1].Assets));
        Assert.All(group.Layers.Skip(2),layer=>Assert.Empty(layer.Assets));
    }

    [Fact]
    public void SnapshotCatalogIsLazyAndFiltersRequestedIds()
    {
        var snapshot=new CompatibleSettingsSnapshot(Encoding.UTF8.GetBytes(Xml));
        Assert.False(snapshot.NativeVisuals.IsValueCreated);
        var catalog=snapshot.NativeVisuals.Value;
        Assert.Same(catalog,snapshot.NativeVisuals.Value);
        Assert.Equal(new[]{"house","other"},catalog.ForItems(["other","house","absent"]).Select(i=>i.Name));
    }
}
