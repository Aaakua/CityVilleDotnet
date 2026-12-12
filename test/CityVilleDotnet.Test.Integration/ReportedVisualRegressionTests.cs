using CityVilleDotnet.Api.Data;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;
using System.Xml.Linq;

namespace CityVilleDotnet.Test.Integration;

public sealed class ReportedVisualRegressionTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "cv-reported-" + Guid.NewGuid().ToString("N"));
    private const string Fox = "assets/zoo/animals_mountain/animal_fox/";
    private const string Atlas = Fox + "animal_fox_SE_pb_51x48.png";
    private const string Tex = Fox + "animal_fox_tex_01.png";
    private const string Icon = "assets/test/fox_icon.png";
    public ReportedVisualRegressionTests() => Directory.CreateDirectory(Path.Combine(_root, "assets"));

    private void Png(string path, int w, int h)
    {
        var file = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using var bitmap = new SKBitmap(w, h);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(file, data.ToArray());
    }

    private XDocument Build(string body)
    {
        var file = Path.Combine(_root, "gameSettings.xml");
        var original = "<settings>" + body + "</settings>";
        File.WriteAllText(file, original);
        var bytes = CompatibleGameSettings.Build(_root, NullLogger.Instance);
        Assert.Equal(original, File.ReadAllText(file));
        return XDocument.Parse(System.Text.Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'));
    }

    [Theory]
    [InlineData("animal_fox", "ALL", "SE", 52)]
    [InlineData("animal_natlpark_fox", "SE", "SE", 52)]
    [InlineData("animal_natlpark_fox", "SW", "SW", 50)]
    public void FoxShader_RepairsOnlyAnimation(string name, string direction, string angle, int width)
    {
        Png(Atlas, 306, 288);
        Png(Tex, 128, 128);
        var doc = Build($"<items><item name='{name}'><sizeX>1</sizeX><image name='static' direction='{direction}'><image className='AnimatedShaderBitmap' numFrames='35' frameWidth='{width}' frameHeight='48' fps='18' offsetX='-16' offsetY='1'><asset name='animation' url='{Fox}animal_fox_{angle}_pb_{width}x48.png'/><asset name='texture' url='{Tex}'/></image></image></item></items>");
        var img = doc.Descendants("image").Single(x => x.Attribute("className") is not null);
        Assert.Equal("51", (string?)img.Attribute("frameWidth"));
        Assert.Equal("35", (string?)img.Attribute("numFrames"));
        Assert.Equal("18", (string?)img.Attribute("fps"));
        Assert.Equal("-16", (string?)img.Attribute("offsetX"));
        Assert.Equal(Atlas, (string?)img.Elements("asset").First().Attribute("url"));
        Assert.Equal(Tex, (string?)img.Elements("asset").Last().Attribute("url"));
        Assert.Equal(direction, (string?)img.Parent!.Attribute("direction"));
    }

    [Fact]
    public void FoxShader_InsufficientFramesDoesNotReplace()
    {
        Png(Atlas, 51, 48);
        Png(Tex, 128, 128);
        var doc = Build($"<items><item name='animal_fox'><image name='static' direction='ALL'><image className='AnimatedShaderBitmap' numFrames='35' frameWidth='52' frameHeight='48'><asset name='animation' url='{Fox}animal_fox_SE_pb_52x48.png'/><asset name='texture' url='{Tex}'/></image></image></item></items>");
        Assert.Equal("52", (string?)doc.Descendants("image").Last().Attribute("frameWidth"));
    }

    [Fact]
    public void CollectionToken_UsesExactSourceItemIcon()
    {
        Png(Icon, 75, 75);
        var doc = Build($"<collections><collection><collectables><collectable name='animal_natlpark_fox_token'/></collectables></collection></collections><items><item name='animal_natlpark_fox_token'><cost>100</cost></item><item name='animal_natlpark_fox'><image name='icon' url='{Icon}'/></item><item name='unrelated_token'/></items>");
        var token = doc.Descendants("item").First();
        Assert.Equal(2, token.Elements("image").Count());
        Assert.All(token.Elements("image"), x => Assert.Equal(Icon, (string?)x.Attribute("url")));
        Assert.Equal("100", token.Element("cost")!.Value);
        Assert.Empty(doc.Descendants("item").Last().Elements("image"));
    }

    [Fact]
    public void CollectionIcon_UsesSurvivingSameItemVariant()
    {
        Png(Icon, 75, 75);
        var doc = Build($"<collections><collection><collectables><collectable name='test_pin'/></collectables></collection></collections><items><item name='test_pin'><image name='icon' url='{Icon}'/><image name='initial' url='assets/test/missing.png'/></item></items>");
        Assert.All(doc.Descendants("image"), x => Assert.Equal(Icon, (string?)x.Attribute("url")));
    }

    [Fact]
    public void CollectionToken_WithoutOriginalDonorRemainsUnchanged()
    {
        var doc = Build("<collections><collection><collectables><collectable name='animal_natlpark_fox_token'/></collectables></collection></collections><items><item name='animal_natlpark_fox_token'/><item name='animal_natlpark_fox'><image name='icon' url='assets/test/missing.png'/></item></items>");
        Assert.Empty(doc.Descendants("item").First().Elements("image"));
    }

    private const string Ship = "assets/decorations/deco_alien_rescue_ship/";

    [Theory]
    [InlineData(1, "SW", 208, -30)]
    [InlineData(8, "SE", 204, -21)]
    public void AlienShip_UsesOriginalCompositeWhenAllLayersMissing(int stage, string direction, int width, int offset)
    {
        var donor = Ship + "mun_ufo_mothership_lv2_" + direction + ".png";
        Png(donor, width, 185);
        var doc = Build($"<items><item name='deco_alien_rescue_ship_{stage}'><sizeX>4</sizeX><sizeY>4</sizeY><image name='static' direction='{direction}' width='208' height='185'><image url='{Ship}missing.png'/><image className='AnimatedBitmap'><asset url='{Ship}light.png'/></image></image></item></items>");
        var item = doc.Descendants("item").Single();
        var group = item.Element("image")!;
        var layer = group.Elements("image").Single();
        Assert.Equal(donor, (string?)layer.Attribute("url"));
        Assert.Equal(offset.ToString(), (string?)layer.Attribute("offsetX"));
        Assert.Equal(width.ToString(), (string?)group.Attribute("width"));
        Assert.Equal(direction, (string?)group.Attribute("direction"));
        Assert.Equal("4", item.Element("sizeX")!.Value);
        Assert.Equal("4", item.Element("sizeY")!.Value);
        Assert.Empty(group.Descendants("asset"));
    }

    [Fact]
    public void AlienShip_LeavesPartiallySurvivingGroupUntouched()
    {
        Png(Ship + "mun_ufo_mothership_lv2_SW.png", 208, 185);
        Png(Ship + "surviving.png", 30, 30);
        var doc = Build($"<items><item name='deco_alien_rescue_ship_2'><image name='static' direction='SW'><image url='{Ship}surviving.png'/><image url='{Ship}missing.png'/></image></item></items>");
        Assert.Equal(2, doc.Descendants("image").First().Elements("image").Count());
    }

    [Fact]
    public void AlienShip_DoesNotUseWrongOrientationOrReplaceCharacter()
    {
        Png(Ship + "mun_ufo_mothership_lv2_SE.png", 204, 185);
        var doc = Build($"<items><item name='deco_alien_rescue_ship_1'><image name='static' direction='SW'><image url='{Ship}missing.png'/></image></item><item name='deco_alien_rescue_alien_dad'><image name='static' direction='SE'><image url='{Ship}missing.png'/></image></item></items>");
        Assert.All(doc.Descendants("image").Where(i => i.Attribute("url") is not null), i => Assert.Equal(Ship + "missing.png", (string?)i.Attribute("url")));
    }

    [Fact]
    public void VillaIgualdad_AllMissingTilesUseOneStaticGroupAndPreserveState()
    {
        const string folder = "assets/neighborhoods/neig_neighborhood16/neig_neighborhood16_";
        Png(folder+"icon.png",75,75);
        var doc = Build($"<items><item name='hood_agnostic_level1'><sizeX>8</sizeX><image name='house2' direction='NE'><hotspots><hotspot x='0' y='0.3'/></hotspots><image type='building' url='{folder}lv3_SW_r1_c1.png'/><image type='building' url='{folder}lv3_SW_r1_c2.png'/></image></item></items>");
        var g = doc.Descendants("item").Single().Element("image")!;
        Assert.Equal("house2",(string?)g.Attribute("name"));
        Assert.Equal("NE",(string?)g.Attribute("direction"));
        Assert.Equal("320",(string?)g.Attribute("width"));
        Assert.Equal(folder+"lv1_SW.png",(string?)g.Elements("image").Single().Attribute("url"));
        Assert.Single(g.Descendants("hotspot"));
        Assert.Equal("8",doc.Descendants("sizeX").Single().Value);
    }

    [Fact]
    public void VillaIgualdad_PartialOriginalTilesStayIntact()
    {
        const string folder = "assets/neighborhoods/neig_neighborhood16/neig_neighborhood16_";
        Png(folder+"icon.png",75,75);
        Png(folder+"lv3_SW_r1_c1.png",100,100);
        var doc = Build($"<items><item name='hood_agnostic_level1'><image name='house2' direction='SW'><image url='{folder}lv3_SW_r1_c1.png'/><image url='{folder}lv3_SW_r1_c2.png'/></image></item></items>");
        Assert.Equal(2,doc.Descendants("item").Single().Element("image")!.Elements("image").Count());
    }

    [Fact]
    public void VillaIgualdad_PrefersOriginalLowerLevelOverIcon()
    {
        const string folder = "assets/neighborhoods/neig_neighborhood16/neig_neighborhood16_";
        Png(folder+"icon.png",75,75);
        Png(folder+"lv1_SE.png",320,160);
        var doc = Build($"<items><item name='hood_agnostic_level1'><image name='house3' direction='SE'><image url='{folder}lv4_SE_r1_c1.png'/></image></item></items>");
        var g=doc.Descendants("item").Single().Element("image")!;
        Assert.Equal("160",(string?)g.Attribute("height"));
        Assert.Equal(folder+"lv1_SE.png",(string?)g.Element("image")!.Attribute("url"));
    }

    [Fact]
    public void WaterTower_MissingLevelSixAnimationDoesNotObscureStaticSprite()
    {
        const string folder="assets/skyscrapers/sky_water_skyscraper/sky_water_skyscraper_";
        Png(folder+"lv6_icon.png",75,75);
        var doc=Build($"<items><item name='skyscraper_water_6'><image name='grown' phase='wonder' width='178' height='430'><image type='building' url='{folder}lv6_SW.png'/><image className='AnimatedBitmap'><asset url='{folder}lv6_anim_SW_7_42x198.png'/></image></image></item></items>");
        var g=doc.Descendants("item").Single().Element("image")!;
        Assert.Single(g.Elements("image"));
        Assert.Equal("wonder",(string?)g.Attribute("phase"));
        Assert.Equal("430",(string?)g.Attribute("height"));
    }

    public void Dispose() => Directory.Delete(_root, true);

    private const string Euro = "assets/stadiums/euro_stadium/mun_euro_stadium/";
    private static string EuroGroup(string direction, string layers) =>
        $"<image name='static' direction='{direction}' width='487' height='299'><image url='{Euro}mun_euro_stadium_{direction}.png' offsetX='-119' offsetY='-1'/>{layers}</image>";
    private static string EuroLayer(string file) =>
        $"<image className='AnimatedBitmap' numFrames='12' frameWidth='36' frameHeight='28' fps='6'><asset name='base' url='{Euro}{file}'/></image>";

    [Theory]
    [InlineData("SW")]
    [InlineData("SE")]
    public void EuroStadium_OmitsMissingOptionalLayersAndPreservesBase(string direction)
    {
        Png(Euro + $"mun_euro_stadium_{direction}.png", 487, 299);
        var layer = EuroLayer($"FX_light_flash_01_{direction}_12_36x28.png");
        var doc = Build($"<items><item name='euro_stadium'><sizeX>6</sizeX><cost>150000</cost>{EuroGroup(direction, layer)}</item></items>");
        var item = doc.Descendants("item").Single();
        var group = item.Element("image")!;
        Assert.Single(group.Elements("image"));
        Assert.Equal("487", (string?)group.Attribute("width"));
        Assert.Equal("-119", (string?)group.Element("image")!.Attribute("offsetX"));
        Assert.Equal("150000", item.Element("cost")!.Value);
        Assert.Equal("6", item.Element("sizeX")!.Value);
    }

    [Fact]
    public void EuroStadium_PreservesOriginalAnimation()
    {
        Png(Euro + "mun_euro_stadium_SW.png", 487, 299);
        const string flash = "FX_light_flash_01_SW_12_36x28.png";
        Png(Euro + flash, 144, 84);
        var doc = Build($"<items><item name='euro_stadium'>{EuroGroup("SW", EuroLayer(flash))}</item></items>");
        Assert.Equal(Euro + flash, (string?)doc.Descendants("asset").Single().Attribute("url"));
    }

    [Fact]
    public void EuroStadium_DoesNotAlterOtherItemsOrUnknownLayers()
    {
        Png(Euro + "mun_euro_stadium_SW.png", 487, 299);
        var known = EuroLayer("FX_light_flash_01_SW_12_36x28.png");
        var unknown = EuroLayer("unknown.png");
        var doc = Build($"<items><item name='euro_stadium'>{EuroGroup("SW", unknown)}</item><item name='other_stadium'>{EuroGroup("SW", known)}</item></items>");
        Assert.Equal(2, doc.Descendants("asset").Count());
    }

    [Fact]
    public void EuroStadium_WithoutBaseDoesNotHideMissingLayers()
    {
        var doc = Build($"<items><item name='euro_stadium'>{EuroGroup("SW", EuroLayer("FX_light_flash_01_SW_12_36x28.png"))}</item></items>");
        Assert.Single(doc.Descendants("asset"));
    }

    [Fact]
    public void EuroStadium_PreservesRecoveredAtlas()
    {
        Png(Euro + "mun_euro_stadium_SW.png", 487, 299);
        Png(Euro + "FX_light_flash_01_SE_12_36x28.png", 144, 84);
        var doc = Build($"<items><item name='euro_stadium'>{EuroGroup("SW", EuroLayer("FX_light_flash_01_SW_12_36x28.png"))}</item></items>");
        Assert.Equal(Euro + "FX_light_flash_01_SE_12_36x28.png", (string?)doc.Descendants("asset").Single().Attribute("url"));
    }

    private const string DanceClub = "assets/downtown/businesses/bus_glass_dance_club/";
    private static string DanceGroup(string direction, string layers) =>
        $"<image name='static' direction='{direction}' width='206' height='152'><image url='{DanceClub}bus_glass_dance_club_{direction}.png' offsetX='-12'/>{layers}</image>";
    private static string DanceLayer(string file) =>
        $"<image className='AnimatedBitmap' numFrames='16' frameWidth='22' frameHeight='30'><asset name='base' url='{DanceClub}{file}'/></image>";

    [Theory]
    [InlineData("bus_glass_dance_club", "SW")]
    [InlineData("bus_glass_dance_club", "SE")]
    [InlineData("bus_glass_dance_club_2", "SW")]
    [InlineData("bus_glass_dance_club_2", "SE")]
    public void GlassDanceClub_RemovesOnlyKnownMissingOverlays(string id, string direction)
    {
        Png(DanceClub + $"bus_glass_dance_club_{direction}.png", 206, 152);
        var light = DanceLayer($"bus_galss_dance_club_anim_light_01_{direction}_16_22x30.png");
        var grid = DanceLayer($"bus_glass_dance_club_anim_grid_01_{direction}_60_20x10.png");
        var dj = DanceLayer($"bus_dance_club_DJ_anim_{direction}_60_34x56.png");
        var doc = Build($"<items><item name='{id}'><cost>700</cost>{DanceGroup(direction, light + light + grid + dj)}</item></items>");
        var item = doc.Descendants("item").Single();
        Assert.Single(item.Element("image")!.Elements("image"));
        Assert.Equal("-12", (string?)item.Element("image")!.Element("image")!.Attribute("offsetX"));
        Assert.Equal("700", item.Element("cost")!.Value);
    }

    [Fact]
    public void GlassDanceClub_PreservesExistingAndRecoveredAtlases()
    {
        Png(DanceClub + "bus_glass_dance_club_SW.png", 206, 152);
        const string original = "bus_galss_dance_club_anim_light_01_SW_16_22x30.png";
        const string recovered = "bus_galss_dance_club_anim_light_02_SE_16_22x30.png";
        Png(DanceClub + original, 88, 120);
        Png(DanceClub + recovered, 88, 120);
        var doc = Build($"<items><item name='bus_glass_dance_club'>{DanceGroup("SW", DanceLayer(original) + DanceLayer("bus_galss_dance_club_anim_light_02_SW_16_22x30.png"))}</item></items>");
        var urls = doc.Descendants("asset").Select(a => (string?)a.Attribute("url")).ToArray();
        Assert.Equal(new[] { DanceClub + original, DanceClub + recovered }, urls);
    }

    [Fact]
    public void GlassDanceClub_DoesNotTouchUnknownLayersOrOtherObjects()
    {
        Png(DanceClub + "bus_glass_dance_club_SW.png", 206, 152);
        var known = DanceLayer("bus_galss_dance_club_anim_light_01_SW_16_22x30.png");
        var doc = Build($"<items><item name='bus_glass_dance_club'>{DanceGroup("SW", DanceLayer("unknown.png"))}</item><item name='other_club'>{DanceGroup("SW", known)}</item></items>");
        Assert.Equal(2, doc.Descendants("asset").Count());
    }

    [Fact]
    public void GlassDanceClub_WithoutOriginalBaseRetainsLayers()
    {
        var doc = Build($"<items><item name='bus_glass_dance_club'>{DanceGroup("SW", DanceLayer("bus_galss_dance_club_anim_light_01_SW_16_22x30.png"))}</item></items>");
        Assert.Single(doc.Descendants("asset"));
    }

    private const string Area51 = "assets/area51/mun_area51/";
    private const string WeddingCosmo = "assets/municipals/mun_wedding_cosmo/";
    private const string WeddingRestaurant = "assets/businesses/bus_wedding_rehersal_restaurant_cosmo/";
    private static string SpecialOverlay(string url) =>
        $"<image className='AnimatedBitmap' numFrames='4' frameWidth='14' frameHeight='84'><asset url='{url}'/></image>";
    private static string SpecialGroup(string direction, string basePath, string layers) =>
        $"<image name='static' direction='{direction}' width='200' height='283'><image url='{basePath}' offsetX='-1'/>{layers}</image>";

    [Theory]
    [InlineData("SW")]
    [InlineData("SE")]
    public void Area51_FinalLevelPreservesBaseAndRemovesKnownMissingEffects(string angle)
    {
        var basePath = Area51 + $"mun_area51_lv6_{angle}.png";
        Png(basePath, 200, 283);
        var layer = SpecialOverlay(Area51 + $"mun_area51_lv6_blue_light_01_{angle}_4_14x84.png");
        var doc = Build($"<items><item name='mun_area51_5'><cost>100</cost>{SpecialGroup(angle, basePath, layer + layer)}</item></items>");
        var item = doc.Descendants("item").Single();
        Assert.Single(item.Element("image")!.Elements("image"));
        Assert.Equal(basePath, (string?)item.Element("image")!.Element("image")!.Attribute("url"));
        Assert.Equal("100", item.Element("cost")!.Value);
    }

    [Theory]
    [InlineData("SW")]
    [InlineData("SE")]
    public void WeddingReception_RemovesKnownMissingCrossFolderEffects(string angle)
    {
        var basePath = WeddingCosmo + $"mun_wedding_cosmopolitan_{angle}.png";
        Png(basePath, 214, 136);
        var lights = SpecialOverlay(WeddingRestaurant + "FX_Light_01_SW_2_16x16.png");
        var top = SpecialOverlay(WeddingCosmo + $"mun_wedding_cosmopolitan_top_{angle}_anim_1_38_20.png");
        var doc = Build($"<items><item name='mun_wedding_reception_cosmo_2'>{SpecialGroup(angle, basePath, lights + top)}</item></items>");
        Assert.Single(doc.Descendants("item").Single().Element("image")!.Elements("image"));
    }

    [Fact]
    public void SpecialOverlays_PreserveOriginalAndRecoveredAtlas()
    {
        var basePath = Area51 + "mun_area51_lv6_SW.png";
        var original = Area51 + "mun_area51_lv6_blue_light_01_SW_4_14x84.png";
        var recovered = Area51 + "mun_area51_lv6_blue_light_02_SE_4_34x120.png";
        Png(basePath, 200, 283);
        Png(original, 28, 168);
        Png(recovered, 68, 240);
        var layer = $"<image className='AnimatedBitmap' numFrames='4' frameWidth='34' frameHeight='120'><asset url='{Area51}mun_area51_lv6_blue_light_02_SW_4_34x120.png'/></image>";
        var doc = Build($"<items><item name='mun_area51_5'>{SpecialGroup("SW", basePath, SpecialOverlay(original) + layer)}</item></items>");
        Assert.Equal(new[] { original, recovered }, doc.Descendants("asset").Select(a => (string?)a.Attribute("url")).ToArray());
    }

    [Fact]
    public void SpecialOverlays_LeaveUnknownLayersAndLowerLevelsUnchanged()
    {
        var basePath = Area51 + "mun_area51_lv6_SW.png";
        Png(basePath, 200, 283);
        var known = SpecialOverlay(Area51 + "mun_area51_lv6_blue_light_01_SW_4_14x84.png");
        var unknown = SpecialOverlay(Area51 + "unknown.png");
        var doc = Build($"<items><item name='mun_area51_5'>{SpecialGroup("SW", basePath, unknown)}</item><item name='mun_area51_4'>{SpecialGroup("SW", basePath, known)}</item></items>");
        Assert.Equal(2, doc.Descendants("asset").Count());
    }

    [Fact]
    public void SpecialOverlays_WithoutBaseDoNotHideMissingArt()
    {
        var layer = SpecialOverlay(WeddingRestaurant + "FX_Light_01_SW_2_16x16.png");
        var doc = Build($"<items><item name='mun_wedding_reception_cosmo_2'>{SpecialGroup("SW", WeddingCosmo + "mun_wedding_cosmopolitan_SW.png", layer)}</item></items>");
        Assert.Single(doc.Descendants("asset"));
    }

    [Theory]
    [InlineData("bus_night_movie_theater", "SW", "assets/businesses/bus_night_movie_theater/", "bus_night_movie_theater_", "FX_pink_01_7_144x106.png")]
    [InlineData("bus_night_movie_theater", "SE", "assets/businesses/bus_night_movie_theater/", "bus_night_movie_theater_", "FX_roof_8_64x50.png")]
    [InlineData("mun_floating_museum", "SE", "assets/municipals/mun_floating_museum/", "mun_floating_museum_", "mun_floating_museum_propeller1_12_50x30.png")]
    [InlineData("deco_floating_museum", "SE", "assets/municipals/mun_floating_museum/", "mun_floating_museum_", "mun_floating_museum_flag1_24_24x34.png")]
    [InlineData("hall_mun_ghoulish_amusement_park", "SW", "assets/municipals/hall_mun_ghoulish_amusement_park/", "bus_ghoulish_amusement_park_", "bus_ghoulish_amusement_park_flagB_20_14x30.png")]
    [InlineData("hall_mun_ghoulish_amusement_park", "SE", "assets/municipals/hall_mun_ghoulish_amusement_park/", "bus_ghoulish_amusement_park_", "bus_ghoulish_amusement_park_coaster_40_146x50.png")]
    public void CinemaMuseumPark_OmitsKnownMissingLayersOnly(string id, string angle, string folder, string prefix, string file)
    {
        var basePath = folder + prefix + angle + ".png";
        Png(basePath, 200, 283);
        var layer = SpecialOverlay(folder + angle + "_" + file);
        var unknown = SpecialOverlay(folder + "unknown.png");
        var doc = Build($"<items><item name='{id}'><cost>100</cost>{SpecialGroup(angle, basePath, layer + layer + unknown)}</item></items>");
        var item = doc.Descendants("item").Single();
        Assert.Equal(folder + "unknown.png", (string?)item.Descendants("asset").Single().Attribute("url"));
        Assert.Equal(basePath, (string?)item.Element("image")!.Element("image")!.Attribute("url"));
        Assert.Equal("100", item.Element("cost")!.Value);
        Assert.Equal("-1", (string?)item.Element("image")!.Element("image")!.Attribute("offsetX"));
    }

    [Fact]
    public void FloatingMuseum_PreservesOriginalAndRecoveredAtlasAndShadow()
    {
        const string folder = "assets/municipals/mun_floating_museum/";
        const string basePath = folder + "mun_floating_museum_SE.png";
        const string original = folder + "SE_mun_floating_museum_flag1_24_24x34.png";
        const string recovered = folder + "SW_mun_floating_museum_propeller1_12_50x30.png";
        Png(basePath, 178, 192);
        Png(original, 144, 136);
        Png(recovered, 200, 90);
        var layer = $"<image className='AnimatedBitmap' numFrames='12' frameWidth='50' frameHeight='30'><asset url='{folder}SE_mun_floating_museum_propeller1_12_50x30.png'/></image>";
        var doc = Build($"<items><item name='mun_floating_museum'>{SpecialGroup("SE", basePath, SpecialOverlay(original) + layer + $"<image url='{folder}mun_floating_museum_shadow.png'/>")}</item></items>");
        Assert.Equal(new[] { original, recovered }, doc.Descendants("asset").Select(a => (string?)a.Attribute("url")).ToArray());
        Assert.Contains(doc.Descendants("image"), i => (string?)i.Attribute("url") == folder + "mun_floating_museum_shadow.png");
    }

    [Fact]
    public void CinemaMuseumPark_WithoutMatchingBaseOrWithOtherIdDoesNotHideMissingArt()
    {
        const string folder = "assets/businesses/bus_night_movie_theater/";
        var path = folder + "bus_night_movie_theater_SW.png";
        var layer = SpecialOverlay(folder + "SW_FX_roof_8_64x50.png");
        var doc = Build($"<items><item name='bus_night_movie_theater'>{SpecialGroup("SW", path, layer)}</item></items>");
        Assert.Single(doc.Descendants("asset"));
        Png(path, 182, 158);
        doc = Build($"<items><item name='other_theater'>{SpecialGroup("SW", path, layer)}</item></items>");
        Assert.Single(doc.Descendants("asset"));
    }

    [Theory]
    [InlineData("deco_ski_slope", "SW")]
    [InlineData("deco_ski_slope", "SE")]
    [InlineData("mun_ski_slope", "SW")]
    [InlineData("mun_ski_slope", "SE")]
    [InlineData("bus_advancedskihill", "SW")]
    [InlineData("bus_advancedskihill", "SE")]
    public void SkiOverlays_RemoveOnlyAuditedMissingLayersWithExactBase(string id, string angle)
    {
        const string slope = "assets/municipals/mun_ski_slope/";
        const string advanced = "assets/businesses/bus_advancedskihill/";
        const string effects = "assets/decorations/deco_advancedskihill/";
        var isAdvanced = id == "bus_advancedskihill";
        var basePath = (isAdvanced ? advanced + "bus_advancedskihill_" : slope + "mun_ski_slope_") + angle + ".png";
        var missing = isAdvanced ? effects + $"deco_advancedskihill_animA_01_{angle}_27_112x86.png" : slope + $"{angle}_mun_ski_slope_animB_12_8x6.png";
        var unknown = slope + "unknown.png";
        var layer = SpecialOverlay(missing);
        Png(basePath, 200, 180);
        var doc = Build($"<items><item name='{id}'><cost>100</cost>{SpecialGroup(angle, basePath, layer + layer + SpecialOverlay(unknown))}</item></items>");
        var item = doc.Descendants("item").Single();
        Assert.Equal(unknown, (string?)item.Descendants("asset").Single().Attribute("url"));
        Assert.Equal(basePath, (string?)item.Element("image")!.Element("image")!.Attribute("url"));
        Assert.Equal("100", item.Element("cost")!.Value);
        Assert.Equal("-1", (string?)item.Element("image")!.Element("image")!.Attribute("offsetX"));
    }

    [Fact]
    public void SkiOverlays_PreserveExistingAndRecoveredAtlas()
    {
        const string folder = "assets/municipals/mun_ski_slope/";
        const string basePath = folder + "mun_ski_slope_SW.png";
        const string original = folder + "SW_mun_ski_slope_animA_48_80x94.png";
        const string recovered = folder + "SE_mun_ski_slope_animB_12_8x6.png";
        Png(basePath, 194, 180);
        Png(original, 80, 94);
        Png(recovered, 32, 18);
        var layer = $"<image className='AnimatedBitmap' numFrames='12' frameWidth='8' frameHeight='6'><asset url='{folder}SW_mun_ski_slope_animB_12_8x6.png'/></image>";
        var doc = Build($"<items><item name='mun_ski_slope'>{SpecialGroup("SW", basePath, SpecialOverlay(original) + layer)}</item></items>");
        Assert.Equal(new[] { original, recovered }, doc.Descendants("asset").Select(a => (string?)a.Attribute("url")).ToArray());
    }

    [Fact]
    public void SkiOverlays_NoBaseOrOtherIdKeepsMissingLayers()
    {
        const string folder = "assets/municipals/mun_ski_slope/";
        var basePath = folder + "mun_ski_slope_SW.png";
        var layer = SpecialOverlay(folder + "SW_mun_ski_slope_animB_12_8x6.png");
        var doc = Build($"<items><item name='mun_ski_slope'>{SpecialGroup("SW", basePath, layer)}</item></items>");
        Assert.Single(doc.Descendants("asset"));
        Png(basePath, 194, 180);
        doc = Build($"<items><item name='other_slope'>{SpecialGroup("SW", basePath, layer)}</item></items>");
        Assert.Single(doc.Descendants("asset"));
    }

    private static string BridgePairXml(string folder, int level, string angle, bool extra = false)
    {
        var suffix = level == 1 ? "" : "_" + level;
        var rail = level == 1 ? folder + "standard/deco_bridge01" : folder + $"deco_bridge_upgrade_0{level}/deco_bridge0{level}";
        var height = level == 1 ? 177 : 260;
        return $"<item name='bridge_right{suffix}'><attached_deco deco='bridge_right_rail{suffix}'/><image name='static' direction='{angle}' width='316' height='{height}'><image url='{folder}standard/deco_bridge02_SW.png' offsetY='{height - 62}'/><image url='{rail}_rail_back_SW.png' offsetX='-191'/></image></item>" +
               $"<item name='bridge_right_rail{suffix}'><cost>100</cost><image name='static' direction='{angle}' width='316' height='{height}'><image url='{rail}_rail_front_SW.png' offsetX='-291'/>{(extra ? "<image url='assets/unknown.png'/>" : "")}</image></item>";
    }

    [Theory]
    [InlineData(2, "SW", false)]
    [InlineData(3, "SE", false)]
    [InlineData(4, "NE", false)]
    [InlineData(2, "NW", true)]
    [InlineData(3, "SW", true)]
    [InlineData(4, "SE", true)]
    public void BridgeVisualPairs_UseMatchedStandardArtAndPreserveIdentity(int level, string angle, bool night)
    {
        var folder = night ? "assets/environment/night/roads/bridge/" : "assets/road/bridge/";
        Png(folder + "standard/deco_bridge02_SW.png", 131, 80);
        Png(folder + "standard/deco_bridge01_rail_back_SW.png", 316, 167);
        Png(folder + "standard/deco_bridge01_rail_front_SW.png", 316, 177);
        var items = "<items>" + BridgePairXml(folder, 1, angle) + BridgePairXml(folder, level, angle) + "</items>";
        var doc = Build(night ? "<themes><theme>" + items + "</theme></themes>" : items);
        var target = doc.Descendants("item").Single(i => (string?)i.Attribute("name") == $"bridge_right_{level}");
        var front = doc.Descendants("item").Single(i => (string?)i.Attribute("name") == $"bridge_right_rail_{level}");
        Assert.Equal($"bridge_right_rail_{level}", (string?)target.Element("attached_deco")!.Attribute("deco"));
        Assert.Equal("100", front.Element("cost")!.Value);
        Assert.Equal("177", (string?)target.Element("image")!.Attribute("height"));
        Assert.Equal("115", (string?)target.Element("image")!.Element("image")!.Attribute("offsetY"));
        Assert.Equal(folder + "standard/deco_bridge01_rail_back_SW.png", (string?)target.Descendants("image").Last().Attribute("url"));
        Assert.Equal(folder + "standard/deco_bridge01_rail_front_SW.png", (string?)front.Descendants("image").Last().Attribute("url"));
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void BridgeVisualPairs_KeepBothTargetsWhenOneOriginalExistsOrDonorOrShapeInvalid(bool upgradedExists, bool missingDonor, bool extra)
    {
        const string folder = "assets/road/bridge/";
        Png(folder + "standard/deco_bridge02_SW.png", 131, 80);
        Png(folder + "standard/deco_bridge01_rail_back_SW.png", 316, 167);
        if (!missingDonor) Png(folder + "standard/deco_bridge01_rail_front_SW.png", 316, 177);
        if (upgradedExists) Png(folder + "deco_bridge_upgrade_02/deco_bridge02_rail_back_SW.png", 316, 199);
        var doc = Build("<items>" + BridgePairXml(folder, 1, "SW") + BridgePairXml(folder, 2, "SW", extra) + "</items>");
        var target = doc.Descendants("item").Single(i => (string?)i.Attribute("name") == "bridge_right_2");
        var front = doc.Descendants("item").Single(i => (string?)i.Attribute("name") == "bridge_right_rail_2");
        Assert.Contains(target.Descendants("image"), i => (string?)i.Attribute("url") == folder + "deco_bridge_upgrade_02/deco_bridge02_rail_back_SW.png");
        Assert.Contains(front.Descendants("image"), i => (string?)i.Attribute("url") == folder + "deco_bridge_upgrade_02/deco_bridge02_rail_front_SW.png");
    }
}
