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

    [Fact]
    public void CatalogPreservesDistinctGateTypesAndRawUpgradeValues()
    {
        const string xml = """
            <settings><items><item name="station"><gates>
              <gate name="build" type="composite"><key name="materials" amount="1"/><key name="crew" amount="1"/></gate>
              <gate name="materials" type="inventory" data="currentInventory"><key name="wood" amount="12" viral="request" keepOnComplete="false" removeAllOnComplete="true"/></gate>
              <gate name="crew" type="crew"><key name="staff" amount="4"/></gate>
            </gates><upgrade item="station_2" cashcost="50"/></item><item name="other"/></items></settings>
            """;
        var catalog=NativeVisualCatalog.Read(Encoding.UTF8.GetBytes(xml));
        var item=Assert.Single(catalog.ForItems(["station"]));
        Assert.Equal(new[]{"composite","inventory","crew"},item.Gates.Select(g=>g.Type));
        Assert.Equal(new[]{"materials","crew"},item.Gates[0].Keys.Select(k=>k.Name));
        var key=Assert.Single(item.Gates[1].Keys);
        Assert.Equal(new NativeGateKey("wood","12","request","false","true"),key);
        Assert.Equal("currentInventory",item.Gates[1].Data);
        Assert.Equal("station_2",item.UpgradeTarget);
        Assert.Equal("50",item.UpgradePrice);
        Assert.Empty(Assert.Single(catalog.ForItems(["other"])).Gates);
    }

    [Fact]
    public void MissingAndMalformedAmountsAreNotInvented()
    {
        const string xml="<settings><items><item name='site'><gates><gate name='build'><key name='a'/><key name='b' amount='invalid'/></gate></gates></item></items></settings>";
        var item=Assert.Single(NativeVisualCatalog.Read(Encoding.UTF8.GetBytes(xml)).ForItems(["site"]));
        var gate=Assert.Single(item.Gates);
        Assert.Null(gate.Type);
        Assert.Null(gate.Keys[0].Amount);
        Assert.Equal("invalid",gate.Keys[1].Amount);
        Assert.Null(item.UpgradePrice);
    }
}
