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

    [Fact]
    public void DeclaredUpgradeChainSupportsTwentyLevelsAndRawPrices()
    {
        var xml="<settings><items>"+string.Concat(Enumerable.Range(1,20).Select(i=>
            $"<item name='station_{i}'>"+(i<20?$"<upgrade item='station_{i+1}' cashcost='{i}'/>":"")+"</item>"))+"</items></settings>";
        var chain=Assert.Single(NativeVisualCatalog.Read(Encoding.UTF8.GetBytes(xml)).ForUpgradeChains(["station_1","station_1"]));
        Assert.Equal(19,chain.Steps.Length);
        Assert.Equal("station_20",chain.Steps[^1].Target);
        Assert.Equal("19",chain.Steps[^1].Price);
        Assert.Equal("end",chain.Status);
    }
    [Theory]
    [InlineData("a","cycle")]
    [InlineData("missing","missing")]
    public void DeclaredUpgradeChainReportsBrokenReferences(string target,string status)
    {
        var xml=$"<settings><items><item name='a'><upgrade item='b'/></item><item name='b'><upgrade item='{target}'/></item></items></settings>";
        var chain=Assert.Single(NativeVisualCatalog.Read(Encoding.UTF8.GetBytes(xml)).ForUpgradeChains(["a"]));
        Assert.Equal(status,chain.Status);
        Assert.Equal(target,chain.Steps[^1].Target);
    }
    [Fact]
    public void DeclaredUpgradeChainHasBoundedLengthAndNoInventedInheritance()
    {
        var xml="<settings><items>"+string.Concat(Enumerable.Range(1,40).Select(i=>
            $"<item name='s{i}'><upgrade item='s{i+1}'/></item>"))+"<item name='derived' extends='s1'/></items></settings>";
        var chain=Assert.Single(NativeVisualCatalog.Read(Encoding.UTF8.GetBytes(xml)).ForUpgradeChains(["s1","derived","absent"]));
        Assert.Equal("limit",chain.Status);
        Assert.Equal(32,chain.Steps.Length);
    }

    [Fact]
    public void PreservesRealArchiveInheritancePhasesFrameRatesAndMacroRectangles()
    {
        const string xml="""
        <settings><items><item name="macro_keys_dubai" derivesFrom="base"><image name="static" direction="ALL" phase="test">
        <hotspots><hotspot x="0.6" y="0.2"/></hotspots><image type="building" className="AnimatedBitmap" frameWidth="206.0" frameHeight="130.0" numFrames="30" fps="18"><asset name="base" url="assets/atlas.png"/></image></image>
        <mechanics><gameEventMechanics gameMode="GMPlay"><mechanic type="macroObject" explodeToRect="macro_dubai_rect" macroPrefix="macro_fishing_rect" gateName="pre_upgrade"/></gameEventMechanics></mechanics></item></items>
        <worldRects><worldRect name="macro_dubai_rect"><width>10</width><height>10</height><objects><object id="wr0_item" itemName="bus_key_dubai_coaster" x="6" y="6" direction="0"/></objects></worldRect></worldRects></settings>
        """;
        var item=Assert.Single(NativeVisualCatalog.Read(Encoding.UTF8.GetBytes(xml)).ForItems(["macro_keys_dubai"]));
        Assert.Equal("base",item.Extends);
        var group=Assert.Single(item.Groups);Assert.Equal("test",group.Phase);
        Assert.Equal("0.6",Assert.Single(group.Hotspots).X);
        var layer=Assert.Single(group.Layers);Assert.Equal("18",layer.Fps);Assert.Equal("building",layer.Type);
        Assert.Equal("base",Assert.Single(layer.AssetRoles).Name);
        var macro=Assert.IsType<NativeMacroLayout>(item.MacroLayout);
        Assert.Equal("declared",macro.Status);Assert.Equal("10",macro.Width);Assert.Equal("pre_upgrade",macro.Gate);
        Assert.Equal("macro_fishing_rect",macro.Prefix);
        Assert.Equal("bus_key_dubai_coaster",Assert.Single(macro.Children).ItemName);
        Assert.Equal("6",macro.Children[0].X);
        Assert.Equal("assets/keys/key_dubaiisland/key_dubaiisland_SW.png",item.CompositePreview);
    }

    [Fact]
    public void EquivalentMacroDeclarationsAcrossModesAreRecognized()
    {
        const string xml="""
        <settings><items><item name="macro_airport"><mechanics>
        <gameEventMechanics gameMode="GMPlay"><mechanic type="macroObject" explodeToRect="r" macroPrefix="m"/></gameEventMechanics>
        <gameEventMechanics gameMode="GMEdit"><mechanic type="macroObject" explodeToRect="r" macroPrefix="m"/></gameEventMechanics>
        </mechanics></item></items><worldRects><worldRect name="r"><objects><object id="a" itemName="building"/></objects></worldRect></worldRects></settings>
        """;
        var item=Assert.Single(NativeVisualCatalog.Read(Encoding.UTF8.GetBytes(xml)).ForItems(["macro_airport"]));
        Assert.Equal("declared",item.MacroLayout?.Status);
        Assert.Single(item.MacroLayout!.Children);
        var ambiguous=xml.Replace("gameMode=\"GMEdit\"><mechanic type=\"macroObject\" explodeToRect=\"r\"","gameMode=\"GMEdit\"><mechanic type=\"macroObject\" explodeToRect=\"other\"");
        Assert.Null(Assert.Single(NativeVisualCatalog.Read(Encoding.UTF8.GetBytes(ambiguous)).ForItems(["macro_airport"])).MacroLayout);
    }

    [Fact]
    public void PreservesOriginalWhaleMultigateReferencesAndSeparateTimedAndMaterialGates()
    {
        const string xml="""
        <settings><items><item name="deco_whale_rescue_mama_3"><gates>
        <gate name="build" type="multigate" loadType="dynamic"><gateList><key name="time_unlock" amount="1"/><key name="pre_upgrade" amount="1"/></gateList></gate>
        <gate name="time_unlock" type="timed" time="09/12/2012 00:00:00 PDT" cashCost="10"/>
        <gate name="pre_upgrade" type="inventory" dynamicTuning="player_love"><key name="material_whalerescue_krill" amount="20" viral="grindable" removeAllOnComplete="true"/></gate>
        </gates></item></items></settings>
        """;
        var item=Assert.Single(NativeVisualCatalog.Read(Encoding.UTF8.GetBytes(xml)).ForItems(["deco_whale_rescue_mama_3"]));
        Assert.Empty(item.Gates[0].Keys);
        Assert.Equal(new[]{new NativeGateReference("time_unlock","1"),new NativeGateReference("pre_upgrade","1")},item.Gates[0].References);
        Assert.Equal("dynamic",item.Gates[0].LoadType);
        Assert.Equal("09/12/2012 00:00:00 PDT",item.Gates[1].Time);
        Assert.Equal("10",item.Gates[1].CashCost);
        Assert.Equal("player_love",item.Gates[2].DynamicTuning);
        Assert.Equal("material_whalerescue_krill",Assert.Single(item.Gates[2].Keys).Name);
    }

    [Fact]
    public void PowerRulePreservesLoadModeDurationsCostsAndCap()
    {
        const string xml="""
        <settings><items><item name="mun_dam">
          <mechanics><gameEventMechanics gameMode="GMPlay"><mechanic type="streakData" activeDuration="1"/></gameEventMechanics>
          <gameEventMechanics gameMode="load"><mechanic type="streakData" activeDuration="43200" inactiveDuration="86400" maxStreakLength="7" consumableType="goods" consumableQuantity="600"/></gameEventMechanics></mechanics>
        </item></items></settings>
        """;
        var rule=Assert.Single(NativeVisualCatalog.Read(Encoding.UTF8.GetBytes(xml)).ForItems(["mun_dam"])).PowerRule;
        Assert.Equal(new NativePowerRule("declared","43200","86400","7","goods","600"),rule);
    }

    [Fact]
    public void AmbiguousLoadMechanicsAreNotResolvedByGuessing()
    {
        const string xml="<settings><items><item name='power'><mechanics><gameEventMechanics gameMode='load'><mechanic type='streakData'/><mechanic type='streakData'/></gameEventMechanics></mechanics></item><item name='ordinary'/></items></settings>";
        var items=NativeVisualCatalog.Read(Encoding.UTF8.GetBytes(xml)).ForItems(["power","ordinary"]);
        Assert.Null(items.Single(i=>i.Name=="ordinary").PowerRule);
        Assert.Equal("ambiguous",items.Single(i=>i.Name=="power").PowerRule!.Status);
    }
}
