using CityVilleDotnet.Api.Middleware;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;

namespace CityVilleDotnet.Test.Integration;

// Use the existing collection fixture so the global game settings are initialized
// before the middleware looks up construction placeholders.
[Collection("Database")]
public sealed class AssetRecoveryTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "cityville-assets-" + Guid.NewGuid().ToString("N"));

    public AssetRecoveryTests()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, "gameSettings.xml"), "<gameSettings><items /></gameSettings>");
        File.WriteAllText(Path.Combine(_root, "questSettings.xml"), """
            <quests><quest name="test"><task icon_url="assets/aircraft_carrier/viral_crate_stamp_64x64.png" /></quest></quests>
            """);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task EqualityDistrict_UsesSurvivingChainIcon(int stage)
    {
        WriteIcon("assets/missions/equality_district0_icon.png", 64);
        var response = await Request($"/assets/missions/equality_district{stage}_icon.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("same-item-thumbnail", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 64);
    }

    [Theory]
    [InlineData("aircraft_plane", 2)]
    [InlineData("aircraft_plane", 3)]
    [InlineData("alien", 1)]
    [InlineData("alien", 2)]
    [InlineData("alien", 3)]
    [InlineData("beach_party", 1)]
    [InlineData("beach_party", 2)]
    [InlineData("beach_party", 3)]
    [InlineData("beach_party", 4)]
    [InlineData("bella_shopping_bag", 1)]
    [InlineData("bella_shopping_bag", 2)]
    [InlineData("bella_shopping_bag", 3)]
    [InlineData("briefcase", 3)]
    [InlineData("casino", 2)]
    [InlineData("city_at_night_saga1_", 1)]
    [InlineData("city_at_night_saga1_", 2)]
    [InlineData("city_at_night_saga1_", 3)]
    [InlineData("country_club", 1)]
    [InlineData("country_club", 2)]
    [InlineData("country_club", 3)]
    [InlineData("airport_globe", 2)]
    [InlineData("airport_globe", 3)]
    [InlineData("airport_globe", 4)]
    [InlineData("amphitheater", 1)]
    [InlineData("amphitheater", 2)]
    [InlineData("amphitheater", 3)]
    [InlineData("bus_station", 2)]
    [InlineData("bus_station", 3)]
    [InlineData("catamaran", 1)]
    [InlineData("catamaran", 2)]
    [InlineData("catamaran", 3)]
    [InlineData("dcentral_park", 2)]
    [InlineData("dcentral_park", 3)]
    [InlineData("giant_mall", 1)]
    [InlineData("giant_mall", 2)]
    [InlineData("giant_mall", 3)]
    [InlineData("vlad", 1)]
    [InlineData("vlad", 2)]
    [InlineData("vlad", 3)]
    [InlineData("vlad", 4)]
    [InlineData("super_solar_municipal", 1)]
    [InlineData("super_solar_municipal", 2)]
    [InlineData("super_solar_municipal", 3)]
    [InlineData("super_greenhouse", 1)]
    [InlineData("super_greenhouse", 2)]
    [InlineData("super_greenhouse", 3)]
    [InlineData("windfarm", 1)]
    [InlineData("windfarm", 2)]
    [InlineData("windfarm", 3)]
    [InlineData("new_staffing_agency", 1)]
    [InlineData("new_staffing_agency", 2)]
    [InlineData("new_staffing_agency", 3)]
    [InlineData("new_staffing_agency", 4)]
    [InlineData("permit_factory", 1)]
    [InlineData("permit_factory", 2)]
    [InlineData("permit_factory", 3)]
    [InlineData("glass_factory", 1)]
    [InlineData("glass_factory", 2)]
    [InlineData("glass_factory_blue", 1)]
    [InlineData("glass_factory_blue", 2)]
    [InlineData("glass_factory_green", 1)]
    [InlineData("glass_factory_green", 2)]
    [InlineData("glass_factory_yellow", 1)]
    [InlineData("glass_factory_yellow", 2)]
    [InlineData("cruise_director", 1)]
    [InlineData("cruise_director", 2)]
    [InlineData("cruise_director", 3)]
    [InlineData("cruise_director", 4)]
    [InlineData("cityville_sign", 1)]
    [InlineData("cityville_sign", 2)]
    [InlineData("cityville_sign", 3)]
    [InlineData("mixed_tree", 1)]
    [InlineData("mixed_tree", 2)]
    [InlineData("mixed_tree", 3)]
    [InlineData("equality_plaza", 2)]
    [InlineData("equality_plaza", 3)]
    public async Task MissionStage_UsesOnlyMatchingOriginalAndPreservesBytes(string family, int stage)
    {
        var source = $"assets/missions/{family}0_icon.png";
        var target = $"/assets/missions/{family}{stage}_icon.png";
        WriteIcon(source, 64);
        var file = Path.Combine(_root, source);
        var before = File.ReadAllBytes(file);
        var response = await Request(target);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("mission-stage", response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
        AssertIcon(response, 64);
        using var original = SKBitmap.Decode(before);
        using var rendered = SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        var changes = 0;
        for (var y = 0; y < 64; y++)
        for (var x = 0; x < 64; x++)
        {
            if (original.GetPixel(x, y) == rendered.GetPixel(x, y)) continue;
            Assert.True(x >= 39 && y >= 38);
            changes++;
        }
        Assert.True(changes > 100);
        Assert.Equal(before, File.ReadAllBytes(file));
        var head = await Request(target, method: "HEAD");
        Assert.Equal(response.ContentLength, head.ContentLength);
        Assert.Equal(0, head.Body.Length);
        Assert.False((await Request(target, 200)).Headers.ContainsKey("X-CityVille-Asset"));
    }

    [Theory]
    [InlineData("mixed_tree", 1)]
    [InlineData("mixed_tree", 2)]
    [InlineData("mixed_tree", 3)]
    [InlineData("panda_balloon", 1)]
    [InlineData("panda_balloon", 2)]
    [InlineData("panda_balloon", 3)]
    public async Task OriginalQuestChain_UsesSurvivingStageZeroIcon(string family, int stage)
    {
        WriteIcon($"assets/missions/{family}0_icon.png", 64);
        var response = await Request($"/assets/missions/{family}{stage}_icon.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal(family == "mixed_tree" ? "mission-stage" : "same-item-thumbnail", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 64);
    }

    [Theory]
    [InlineData("vlad5_icon.png")]
    [InlineData("vlad01_icon.png")]
    [InlineData("vlad1_icon.jpg")]
    [InlineData("windfarm4_icon.png")]
    public async Task MissionStage_LeavesUnreviewedVariantsAlone(string filename)
    {
        WriteIcon("assets/missions/vlad0_icon.png", 64);
        WriteIcon("assets/missions/windfarm0_icon.png", 64);
        var response = await Request("/assets/missions/" + filename);
        Assert.NotEqual("mission-stage", response.Headers["X-CityVille-Asset"].ToString());
    }

    [Fact]
    public async Task SameSizeQuestIcon_PreservesOriginalBytes()
    {
        const string donor = "assets/missions/equality_district0_icon.png";
        WriteIcon(donor, 64);
        var original = File.ReadAllBytes(Path.Combine(_root, donor));
        var response = await Request("/assets/missions/equality_district1_icon.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal(original, ((MemoryStream)response.Body).ToArray());
        Assert.Equal((long)original.Length, response.ContentLength);
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task DifferentSizeQuestIcon_StillAdaptsToRequestedDimensions()
    {
        WriteIcon("assets/missions/equality_district0_icon.png", 75);
        var response = await Request("/assets/missions/equality_district1_icon.png");
        Assert.Equal(200, response.StatusCode);
        AssertIcon(response, 64);
    }

    [Fact]
    public async Task MislabeledJpegDonor_DoesNotServeJpegAsPng()
    {
        const string donor = "assets/missions/equality_district0_icon.png";
        WriteIcon(donor, 64);
        var path = Path.Combine(_root, donor);
        using var bitmap = SKBitmap.Decode(path);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 100);
        File.WriteAllBytes(path, data.ToArray());
        var response = await Request("/assets/missions/equality_district1_icon.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("missing-ui-icon", response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("image/png", response.ContentType);
        AssertIcon(response, 64);
    }

    [Fact]
    public async Task TruncatedPngDonor_UsesNeutralIcon()
    {
        const string donor = "assets/missions/equality_district0_icon.png";
        WriteIcon(donor, 64);
        var path = Path.Combine(_root, donor);
        File.WriteAllBytes(path, File.ReadAllBytes(path)[..24]);
        var response = await Request("/assets/missions/equality_district1_icon.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("missing-ui-icon", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 64);
    }

    [Fact]
    public async Task MissingChainDonor_UsesNeutralIconRatherThanUnrelatedArt()
    {
        WriteIcon("assets/missions/panda_balloon0_icon.png", 64);
        var response = await Request("/assets/missions/mixed_tree3_icon.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("missing-ui-icon", response.Headers["X-CityVille-Asset"].ToString());
    }

    [Fact]
    public async Task IndexedQuestIconOutsideViralFolder_ResizesSameStem()
    {
        WriteIcon("assets/aircraft_carrier/viral_crate_stamp_75x75_burst.png", 75);
        var response = await Request("/assets/aircraft_carrier/viral_crate_stamp_64x64.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("same-icon-resized", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 64);
    }

    [Fact]
    public async Task UnindexedMapArt_IsNotResizedAsIcon()
    {
        WriteIcon("assets/buildings/unknown_75x75.png", 75);
        var response = await Request("/assets/buildings/unknown_64x64.png");
        Assert.Equal(404, response.StatusCode);
        Assert.Equal("missing", response.Headers["X-CityVille-Asset"].ToString());
    }

    [Fact]
    public async Task IncorrectSourceDimensions_AreNotAccepted()
    {
        WriteIcon("assets/aircraft_carrier/viral_crate_stamp_75x75_burst.png", 80);
        var response = await Request("/assets/aircraft_carrier/viral_crate_stamp_64x64.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("missing-ui-icon", response.Headers["X-CityVille-Asset"].ToString());
    }

    [Fact]
    public async Task OriginalSuccessfulResponse_IsNotReplaced()
    {
        WriteIcon("assets/missions/equality_district0_icon.png", 64);
        var response = await Request("/assets/missions/equality_district1_icon.png", 200);
        Assert.Equal(200, response.StatusCode);
        Assert.False(response.Headers.ContainsKey("X-CityVille-Asset"));
        Assert.Equal(0, response.Body.Length);
    }

    [Theory]
    [InlineData(1,137,240)]
    [InlineData(2,152,302)]
    [InlineData(3,161,344)]
    [InlineData(4,167,344)]
    [InlineData(5,178,392)]
    [InlineData(6,178,430)]
    public async Task WaterTower_UsesOwnOriginalIcon(int level,int width,int height)
    {
        var prefix = "assets/skyscrapers/sky_water_skyscraper/sky_water_skyscraper_lv"+level;
        WriteIcon(prefix+"_icon.png",75);
        var response=await Request("/"+prefix+"_SW.png");
        Assert.Equal(200,response.StatusCode);
        Assert.Equal("same-object-icon-map",response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store",response.Headers.CacheControl.ToString());
        using var bitmap=SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.Equal(width,bitmap.Width);
        Assert.Equal(height,bitmap.Height);
        Assert.Equal((byte)0,bitmap.GetPixel(0,0).Alpha);
        Assert.True(bitmap.GetPixel(width/2,height-1).Alpha>0);
    }

    [Theory]
    [InlineData("SW")]
    [InlineData("SE")]
    public async Task VillaIgualdad_UsesOwnIconAtMapScale(string direction)
    {
        const string prefix="assets/neighborhoods/neig_neighborhood16/neig_neighborhood16_";
        WriteIcon(prefix+"icon.png",75);
        var response=await Request("/"+prefix+"lv1_"+direction+".png");
        Assert.Equal(200,response.StatusCode);
        Assert.Equal("same-object-icon-map",response.Headers["X-CityVille-Asset"].ToString());
        using var bitmap=SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.Equal(320,bitmap.Width);
        Assert.Equal(394,bitmap.Height);
    }

    [Fact]
    public async Task WaterTower_OriginalResponseHasPriority()
    {
        const string prefix="assets/skyscrapers/sky_water_skyscraper/sky_water_skyscraper_lv1";
        WriteIcon(prefix+"_icon.png",75);
        var response=await Request("/"+prefix+"_SW.png",200);
        Assert.False(response.Headers.ContainsKey("X-CityVille-Asset"));
        Assert.Equal(0,response.Body.Length);
    }


    [Fact]
    public async Task MissingWildernessData_DoesNotRedirectOrUseAnotherTerrain()
    {
        var alternate = Path.Combine(_root, "assets/wilderness/WildernessData/WildernessClientData14.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(alternate)!);
        File.WriteAllText(alternate, "other terrain");
        var response = await Request("/assets/wilderness/WildernessData/WildernessClientData2.txt", 302);
        Assert.Equal(404, response.StatusCode);
        Assert.Equal("missing-world-data", response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
        Assert.Equal(0, response.Body.Length);
    }

    [Fact]
    public async Task WildernessData_OriginalBytesRecoveredWithoutChangingTerrain()
    {
        var file = Path.Combine(_root, "assets/wilderness/WildernessData/WildernessClientData2.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var original = new byte[] { 32, 59, 32, 13, 10, 63, 32 };
        File.WriteAllBytes(file, original);
        var response = await Request("/assets/wilderness/WildernessData/WildernessClientData2.txt", 302);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("text/plain", response.ContentType);
        Assert.Equal(original, ((MemoryStream)response.Body).ToArray());
    }

    [Theory]
    [InlineData("summeradventure")]
    [InlineData("deco_builder_gold")]
    public async Task MissingMarketPromo_UsesNeutralJpegAtOriginalPanelDimensions(string promo)
    {
        var response = await Request($"/assets/market/promo/market2_promoPanel.{promo}.jpg");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("image/jpeg", response.ContentType);
        Assert.Equal("missing-promo-neutral", response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
        using var image = SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.NotNull(image);
        Assert.Equal(207, image!.Width);
        Assert.Equal(331, image.Height);
    }

    [Theory]
    [InlineData("summeradventure")]
    [InlineData("deco_builder_gold")]
    public async Task OriginalMarketPromoResponseHasPriority(string promo)
    {
        var response = await Request($"/assets/market/promo/market2_promoPanel.{promo}.jpg", 200);
        Assert.Equal(200, response.StatusCode);
        Assert.False(response.Headers.ContainsKey("X-CityVille-Asset"));
        Assert.Equal(0, response.Body.Length);
    }

    private void Feed(string path) => File.WriteAllText(Path.Combine(_root, "creatives.xml"),
        $"<feed><media type='image' src='{path}' /></feed>");

    [Theory]
    [InlineData("settings.xml", "tool")]
    [InlineData("gameSettings.xml", "quest_item")]
    [InlineData("settings.xml", "neighborhood_part")]
    public async Task NonPlaceableInitial_UsesExactIconOnly(string file, string type)
    {
        const string path = "assets/ship/viral_deck_64x64.png";
        File.WriteAllText(Path.Combine(_root, file),
            $"<items><item type='{type}' placeable='false'><image name='initial' url='{path}' /></item></items>");
        WriteIcon("assets/ship/viral_deck_90x90_burst.png", 90);
        var response = await Request("/" + path);
        Assert.Equal("same-material-variant", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 64);
    }

    [Fact]
    public async Task Feed_KeepsSmallArtworkAtNativeSizeAndCentersIt()
    {
        const string path = "assets/feed_virals/viral_items_90x90.png";
        Feed(path);
        WriteIcon("assets/municipals/mun_material_icons/viral_items_64x64.png", 64);
        var response = await Request("/" + path);
        Assert.Equal("same-material-variant", response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
        AssertIcon(response, 90);
        using var image = SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.Equal((byte)0, image.GetPixel(20, 45).Alpha);
        Assert.Equal(SKColors.Blue, image.GetPixel(21, 45));
        Assert.Equal(SKColors.Blue, image.GetPixel(68, 45));
        Assert.Equal((byte)0, image.GetPixel(69, 45).Alpha);
        var head = await Request("/" + path, method: "HEAD");
        Assert.Equal(response.Body.Length, head.ContentLength);
        Assert.Equal(0, head.Body.Length);
    }

    [Fact]
    public async Task Feed_UsesSameFolderBeforeOtherArchiveAndPreservesEqualSizeBytes()
    {
        const string path = "assets/feed_virals/viral_tiles_75x75_burst.png";
        Feed(path);
        const string donor = "assets/feed_virals/viral_tiles_75x75.png";
        WriteIcon(donor, 75);
        WriteIcon("assets/municipals/mun_material_icons/viral_tiles_90x90_burst.png", 90);
        var response = await Request("/" + path);
        Assert.Equal(File.ReadAllBytes(Path.Combine(_root, donor)), ((MemoryStream)response.Body).ToArray());
        var success = await Request("/" + path, 200);
        Assert.False(success.Headers.ContainsKey("X-CityVille-Asset"));
    }

    [Theory]
    [InlineData("viral_chain_sw", "viral_chain_sw", 75)]
    [InlineData("viral_chain_anim_30", "viral_chain_anim_30", 75)]
    [InlineData("viral_chain", "viral_chain", 72)]
    [InlineData("viral_chain1", "viral_chain2", 75)]
    public async Task Feed_RejectsFramesWrongDimensionsAndOtherStages(string stem, string donor, int size)
    {
        var path = $"assets/feed_virals/{stem}_90x90.png";
        Feed(path);
        WriteIcon($"assets/feed_virals/{donor}_75x75.png", size);
        Assert.Equal(404, (await Request("/" + path)).StatusCode);
    }

    [Fact]
    public async Task Feed_RejectsUndeclaredAndMapPaths()
    {
        const string path = "assets/ship/viral_deck_90x90.png";
        WriteIcon("assets/ship/viral_deck_75x75.png", 75);
        Assert.Equal(404, (await Request("/" + path)).StatusCode);
        Feed(path);
        File.WriteAllText(Path.Combine(_root, "settings.xml"),
            $"<items><item placeable='true'><image name='static'><image url='{path}' /></image></item></items>");
        Assert.Equal(404, (await Request("/" + path)).StatusCode);
    }

    [Theory]
    [InlineData("initial", "hammer_icon.png", 64)]
    [InlineData("small_icon", "hammer_50x50.png", 50)]
    public async Task Material_UsesUniqueSiblingEvenWithDifferentName(string role, string name, int size)
    {
        var path = $"assets/ship/{name}";
        File.WriteAllText(Path.Combine(_root, "settings.xml"),
            $"<item type='tool' placeable='false'><image name='{role}' url='{path}'/><image name='icon' url='assets/icons/tool_75x75.png'/></item>");
        WriteIcon("assets/icons/tool_75x75.png", 75);
        var response = await Request("/" + path);
        Assert.Equal("same-material-variant", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, size);
    }

    [Fact]
    public async Task Material_ConflictingSiblingDeclarationsAreRejected()
    {
        const string path = "assets/ship/hammer_icon.png";
        foreach (var file in new[] { "settings", "gameSettings" })
        {
            File.WriteAllText(Path.Combine(_root, file + ".xml"),
                $"<item type='tool' placeable='false'><image name='icon' url='assets/icons/{file}_75x75.png'/><image name='initial' url='{path}'/></item>");
            WriteIcon($"assets/icons/{file}_75x75.png", 75);
        }
        Assert.Equal(404, (await Request("/" + path)).StatusCode);
    }

    [Theory]
    [InlineData("countWorldObjectByName")]
    [InlineData("harvestResidenceByName")]
    [InlineData("consumeItemsAtInit")]
    public async Task QuestTask_UsesOnlyNamedCatalogIcon(string action)
    {
        File.WriteAllText(Path.Combine(_root, "gameSettings.xml"), """
            <settings>
              <items><item type="residence" name="cottage"><image name="icon" url="assets/cottage/icon.png" /></item></items>
              <snow_buildings><items><item type="residence" name="cottage"><image name="icon" url="assets/snow/icon.png" /></item></items></snow_buildings>
            </settings>
            """);
        File.WriteAllText(Path.Combine(_root, "questSettings.xml"),
            $"<quests><task action='{action}' type='cottage' icon_url='assets/missions/build_cottage.png'/></quests>");
        WriteIcon("assets/cottage/icon.png", 75);
        var response = await Request("/assets/missions/build_cottage.png");
        Assert.Equal("same-item-thumbnail", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 64);
    }

    [Fact]
    public async Task QuestTask_DoesNotGuessBetweenObjects()
    {
        File.WriteAllText(Path.Combine(_root, "gameSettings.xml"), """
            <settings><items><item type="tool" name="bolt"><image name="icon" url="assets/tools/bolt.png"/></item></items></settings>
            """);
        File.WriteAllText(Path.Combine(_root, "questSettings.xml"), """
            <quests>
              <task action="consumeItemsAtInit" type="bolt" icon_url="assets/missions/tool.png"/>
              <task action="consumeItemsAtInit" type="nail" icon_url="assets/missions/tool.png"/>
            </quests>
            """);
        WriteIcon("assets/tools/bolt.png", 64);
        var response = await Request("/assets/missions/tool.png");
        Assert.Equal("missing-ui-icon", response.Headers["X-CityVille-Asset"].ToString());
    }

    [Theory]
    [InlineData("q1", "wheel", false, "same-event-thumbnail")]
    [InlineData("other", "wheel", false, "missing-ui-icon")]
    [InlineData("q1", "unrelated", false, "missing-ui-icon")]
    [InlineData("q1", "wheel", true, "missing-ui-icon")]
    public async Task QuestStages_RequireConnectedFamilyAndOneSurvivor(string next, string first, bool competing, string expected)
    {
        File.WriteAllText(Path.Combine(_root, "questSettings.xml"), $"""
            <quests>
              <quest name="q0" url="assets/missions/{first}0_icon.png"><sequels><sequel name="{next}"/></sequels></quest>
              <quest name="q1" url="assets/missions/wheel1_icon.png" />
              <quest name="q2" url="assets/missions/wheel2_icon.png" spawns_from="q1"/>
            </quests>
            """);
        WriteIcon($"assets/missions/{first}0_icon.png", 64);
        if (competing) WriteIcon("assets/missions/wheel1_icon.png", 64);
        var response = await Request("/assets/missions/wheel2_icon.png");
        Assert.Equal(expected, response.Headers["X-CityVille-Asset"].ToString());
        if (expected == "same-event-thumbnail") AssertIcon(response, 64);
    }

    [Fact]
    public async Task QuestTask_KeepsExistingMaterialRecovery()
    {
        File.WriteAllText(Path.Combine(_root, "gameSettings.xml"), """
            <settings><items><item type="tool" name="map" placeable="false">
              <image name="icon" url="assets/missions/viral_map_90x90_burst.png" />
            </item></items></settings>
            """);
        File.WriteAllText(Path.Combine(_root, "questSettings.xml"), """
            <quests><task action="consumeItemsAtInit" type="map" icon_url="assets/missions/viral_map_64x64.png"/></quests>
            """);
        WriteIcon("assets/missions/viral_map_90x90_burst.png", 90);
        var response = await Request("/assets/missions/viral_map_64x64.png");
        Assert.Equal("same-material-variant", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 64);
    }

    private const string SignDir = "assets/crops/mastery_rewards/deco_cropmastery_oats/";
    private const string FeedDir = "assets/feed_virals/crop_mastery/";
    private void CropData(string extra = "", string extraFeed = "")
    {
        File.WriteAllText(Path.Combine(_root, "gameSettings.xml"), $"""
            <settings><items>
              <item name="mastery_oats_3" type="decoration"><sizeX>1</sizeX><sizeY>1</sizeY>
                <image name="icon" url="{SignDir}oats_icon.png"/>
                <image name="static" direction="SW" width="126" height="83"><image url="{SignDir}oats_SW.png"/></image>
                <image name="static" direction="SE" width="125" height="83"><image url="{SignDir}oats_SE.png"/></image>
                <image name="levelUpIcon" url="{SignDir}oats2_SW.png"/>
              </item>
              <item name="plot_oats" type="plot_contract">
                <mastery level="1" feedImage="oats_1"/>
                <mastery level="2" feedImage="oats_2"/>
                <mastery level="3" feedImage="oats_3"/>
                <image name="icon" url="assets/crops/plot_oats/icon.png"/>
              </item>
              {extra}
            </items></settings>
            """);
        File.WriteAllText(Path.Combine(_root, "creatives.xml"), $"""
            <creatives>
              <media type="image" imageID="oats_1" src="{FeedDir}oats.1Star.png"/>
              <media type="image" imageID="oats_2" src="{FeedDir}oats.2Star.png"/>
              <media type="image" imageID="oats_3" src="{FeedDir}oats.3Star.png"/>
              {extraFeed}
            </creatives>
            """);
    }

    [Theory]
    [InlineData("oats_SW.png", 126, 83, "crop-mastery-sign")]
    [InlineData("oats_SE.png", 125, 83, "crop-mastery-sign")]
    [InlineData("oats2_SW.png", 114, 129, "crop-mastery-award")]
    public async Task CropSign_RespectsDeclaredBoxAndPresentation(string file, int width, int height, string kind)
    {
        CropData();
        WriteIcon(SignDir + "oats_icon.png", 75);
        var url = "/" + SignDir + file;
        var response = await Request(url);
        Assert.Equal(kind, response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
        using var image = SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.Equal(width, image.Width);
        Assert.Equal(height, image.Height);
        Assert.Equal(SKColors.Blue, image.GetPixel(kind == "crop-mastery-sign" ? 36 : 57, 42));
        Assert.Equal((byte)0, image.GetPixel(width - 1, 0).Alpha);
        var head = await Request(url, method: "HEAD");
        Assert.Equal(response.Body.Length, head.ContentLength);
        Assert.Equal(0, head.Body.Length);
        Assert.False((await Request(url, 200)).Headers.ContainsKey("X-CityVille-Asset"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task CropFeed_UsesExactStarCount(int level)
    {
        CropData();
        WriteIcon("assets/crops/plot_oats/icon.png", 75);
        var response = await Request($"/{FeedDir}oats.{level}Star.png");
        Assert.Equal("crop-mastery-stars", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 90);
        using var image = SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        for (int slot = 0; slot < 3; slot++)
            Assert.Equal(slot < level, image.GetPixel(24 + slot * 21, 77).Red > 200);
    }

    [Fact]
    public async Task CropFeed_RejectsMismatchedRankAndConflictingSource()
    {
        CropData("""
            <item type="plot_contract"><mastery level="1" feedImage="other_1"/><image name="icon" url="assets/crops/other.png"/></item>
            """, $"""
            <media type="image" imageID="other_1" src="{FeedDir}oats.1Star.png"/>
            <media type="image" imageID="oats_1" src="{FeedDir}wrong.2Star.png"/>
            """);
        WriteIcon("assets/crops/plot_oats/icon.png", 75);
        WriteIcon("assets/crops/other.png", 75);
        Assert.Equal(404, (await Request("/" + FeedDir + "oats.1Star.png")).StatusCode);
        Assert.Equal(404, (await Request("/" + FeedDir + "wrong.2Star.png")).StatusCode);
    }

    [Theory]
    [InlineData("oats_SW.png")]
    [InlineData("oats_anim_SW_25_75x75.png")]
    [InlineData("oats_NE.png")]
    public async Task CropSign_InvalidSizeOrUnindexedArtIsRejected(string file)
    {
        CropData();
        WriteIcon(SignDir + "oats_icon.png", 84);
        Assert.Equal(404, (await Request("/" + SignDir + file)).StatusCode);
    }

    [Theory]
    [InlineData("museum_104_icon.png",104,104)]
    [InlineData("museum_104.png",104,104)]
    [InlineData("museum_icon104.png",104,104)]
    [InlineData("museum_104icon.png",104,104)]
    [InlineData("museum_85.png",85,85)]
    [InlineData("museum_125x140.png",125,140)]
    [InlineData("museum_150ui.png",150,150)]
    [InlineData("museum_200_icon.png",200,200)]
    public async Task ExplicitCatalogPicture_KeepsSizeAndDoesNotEnlargeIcon(string leaf, int w, int h)
    {
        var path = "assets/portrait/" + leaf;
        const string donor = "assets/portrait/museum_icon.png";
        WriteIcon(donor, 75);
        File.WriteAllText(Path.Combine(_root,"gameSettings.xml"), $"""
            <settings><items><item name="museum"><image name="icon" url="{donor}" />
            <displayedStats><stat type="picture" value="{path}" /></displayedStats></item></items></settings>
            """);
        var response = await Request("/" + path);
        Assert.Equal("catalog-portrait-icon", response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
        using var bitmap = SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.Equal(w,bitmap.Width);
        Assert.Equal(h,bitmap.Height);
        Assert.Equal(SKColors.Blue,bitmap.GetPixel(w/2,h/2));
        Assert.Equal(0,bitmap.GetPixel(w/2-32,h/2).Alpha);
        var head = await Request("/" + path,method:"HEAD");
        Assert.Equal(response.ContentLength,head.ContentLength);
        Assert.Equal(0,head.Body.Length);
        var original = await Request("/" + path,200);
        Assert.False(original.Headers.ContainsKey("X-CityVille-Asset"));
    }

    [Theory]
    [InlineData("museum_SW.png", "", true)]
    [InlineData("museum_L2_SW.png", "", false)]
    [InlineData("museum_SW.png", "numFrames='3'", false)]
    [InlineData("museum_SE.png", "", false)]
    public async Task CatalogPortrait_OnlyReducesVerifiedStillModel(string model, string extra, bool useModel)
    {
        const string path = "assets/portrait/museum_125x140.png";
        WriteIcon("assets/portrait/museum_icon.png", 75);
        WriteIcon("assets/portrait/" + model, 250);
        File.WriteAllText(Path.Combine(_root,"gameSettings.xml"), $"""
            <settings><items><item name="museum"><image name="icon" url="assets/portrait/museum_icon.png"/>
            <image name="large_icon" url="{path}"/>
            <image name="static" direction="SW"><image type="building" url="assets/portrait/{model}" {extra}/></image>
            </item></items></settings>
            """);
        var response = await Request("/" + path);
        Assert.Equal(useModel ? "catalog-portrait-model" : "catalog-portrait-icon",response.Headers["X-CityVille-Asset"].ToString());
        using var bitmap = SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.Equal(125,bitmap.Width);
        Assert.Equal(140,bitmap.Height);
        Assert.Equal(useModel, bitmap.GetPixel(20,70).Alpha > 0);
    }

    [Theory]
    [InlineData("museum_L3_icon.png", "")]
    [InlineData("museum_L2_icon.png", "<item><image name='static' url='assets/portrait/museum_L2_104.png'/></item>")]
    [InlineData("museum_L2_icon.png", "<item><image name='large_icon' url='assets/portrait/museum_L2_104.png'/><image name='icon' url='assets/portrait/other_icon.png'/></item>")]
    [InlineData("museum_L2_icon.png", "<item><image name='large_icon' url='assets/portrait/museum_L2_104.png' numFrames='10'/></item>")]
    public async Task CatalogPortrait_RejectsConflictingOrNonUiSources(string donor,string other)
    {
        const string path = "assets/portrait/museum_L2_104.png";
        WriteIcon("assets/portrait/" + donor,75);
        File.WriteAllText(Path.Combine(_root,"gameSettings.xml"), $"""
            <settings><items><item><image name="icon" url="assets/portrait/{donor}"/>
            <image name="large_icon" url="{path}"/></item>{other}</items></settings>
            """);
        var response = await Request("/" + path);
        Assert.DoesNotContain("catalog-portrait",response.Headers["X-CityVille-Asset"].ToString());
    }

    private void WriteIcon(string relativePath, int size)
    {
        var path = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var bitmap = new SKBitmap(size, size);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        using var paint = new SKPaint { Color = SKColors.Blue };
        canvas.DrawRect(SKRect.Create(8, 8, size - 16, size - 16), paint);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(path, data.ToArray());
    }

    private void Sprite(string path, int w, int h)
    {
        var full = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        using var bitmap = new SKBitmap(w, h);
        bitmap.Erase(SKColors.Blue);
        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint { Color = SKColors.Red };
        canvas.DrawRect(0, 0, w / 2, h, paint);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(full, data.ToArray());
    }

    [Theory]
    [InlineData("1_NE", "1_SW", 108, 72)]
    [InlineData("1_SW", "1_SW", 108, 72)]
    [InlineData("1_SE", "1_SE", 90, 60)]
    [InlineData("1_NW", "1_SE", 90, 60)]
    [InlineData("2_NE", "2_SW", 109, 73)]
    [InlineData("2_SW", "2_SW", 109, 73)]
    [InlineData("2_SE", "2_SE", 90, 60)]
    [InlineData("2_NW", "2_SE", 90, 60)]
    public async Task RectangularSite_UsesMatchingStage(string target, string source, int height, int expected)
    {
        Sprite($"assets/construction/buildup3x6_{source}.png", 180, height);
        var response = await Request($"/assets/construction/buildup2x4_{target}.png");
        Assert.Equal("site-scaled", response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
        using var bitmap = SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.Equal(120, bitmap.Width);
        Assert.Equal(expected, bitmap.Height);
        Assert.Equal(SKColors.Red, bitmap.GetPixel(20, 20));
        Assert.Equal(SKColors.Blue, bitmap.GetPixel(90, 20));
    }

    [Fact]
    public async Task RailFrame_MirrorsAndFitsWithTransparentMargins()
    {
        Sprite("assets/NPC/Car_train/Train_cart_SW_178x106.png", 178, 106);
        const string target = "assets/NPC/Car_train/Train_cart_SE_172x92.png";
        var response = await Request("/" + target);
        Assert.Equal("rail-single-frame", response.Headers["X-CityVille-Asset"].ToString());
        using var bitmap = SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.Equal(172, bitmap.Width);
        Assert.Equal(92, bitmap.Height);
        Assert.Equal(0, bitmap.GetPixel(1, 32).Alpha);
        Assert.Equal(SKColors.Blue, bitmap.GetPixel(30, 32));
        Assert.Equal(SKColors.Red, bitmap.GetPixel(140, 32));
        Sprite(target, 172, 92);
        var direct = await Request("/" + target);
        Assert.NotEqual("rail-single-frame", direct.Headers["X-CityVille-Asset"].ToString());
    }

    [Theory]
    [InlineData("1_SW", 180, 109)]
    [InlineData("2_SW", 179, 109)]
    [InlineData("3_SW", 180, 109)]
    public async Task RectangularSite_RejectsUnknownOrMismatchedSources(string stage, int w, int h)
    {
        Sprite($"assets/construction/buildup3x6_{stage}.png", w, h);
        var response = await Request($"/assets/construction/buildup2x4_{stage}.png");
        Assert.NotEqual("site-scaled", response.Headers["X-CityVille-Asset"].ToString());
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    public async Task ForecastPanel_ExposesNativeControls(string method)
    {
        var result = await Request("/assets/flyfish/WeatherStation.xml", method: method);
        Assert.Equal(200, result.StatusCode);
        Assert.Equal("weather-layout", result.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("application/xml", result.ContentType);
        Assert.Equal("no-store", result.Headers.CacheControl.ToString());
        var bytes = ((MemoryStream)result.Body).ToArray();
        if (method == "HEAD") { Assert.Empty(bytes); Assert.True(result.ContentLength > 0); return; }
        var doc = System.Xml.Linq.XDocument.Parse(System.Text.Encoding.UTF8.GetString(bytes));
        var controls = doc.Descendants().Where(x => x.Attribute("id") != null)
            .ToDictionary(x => x.Attribute("id")!.Value, x => x.Name.LocalName);
        Assert.Equal("AsWingUI", doc.Root!.Name.LocalName);
        Assert.Equal("JButton", controls["close_btn"]);
        Assert.Equal("JButton", controls["weatherToggleBtn"]);
        Assert.Equal("AssetPane", controls["assetIcon"]);
        Assert.Equal("JLabel", controls["Buildable_1_QuantityText"]);
        Assert.Equal("JButton", controls["buildable_1_buy"]);
        Assert.Equal("JButton", controls["buildable_1_askfriends"]);
        var actions = doc.Descendants("JButton").Where(x => ((string?)x.Attribute("id"))?.StartsWith("buildable_1_", StringComparison.Ordinal) == true)
            .ToDictionary(x => (string)x.Attribute("id")!, x => (
                X: int.Parse(x.Attribute("Location")!.Value.Split(',')[0], System.Globalization.CultureInfo.InvariantCulture),
                W: int.Parse(x.Attribute("Size")!.Value.Split(',')[0], System.Globalization.CultureInfo.InvariantCulture)));
        var ask = actions["buildable_1_askfriends"];
        var buy = actions["buildable_1_buy"];
        Assert.True(ask.W >= 246);
        Assert.True(ask.X + ask.W + 8 <= buy.X);
        Assert.True(buy.X + buy.W <= 662);
        foreach (var type in new[] { "sunny", "showers" })
        for (int d = 1; d <= 5; d++)
        {
            Assert.Equal("JPanel", controls[$"{type}Holder_{d}"]);
            Assert.Equal("AssetPane", controls[$"{type}AssetIcon_{d}"]);
            foreach (var field in new[] { "Day", "Temperature", "Forecast" })
                Assert.Equal("JLabel", controls[$"{type}{field}Text_{d}"]);
            Assert.Equal("JButton", controls[$"sunnyBtn_{d}"]);
        }
    }

    [Theory]
    [InlineData("sunny")]
    [InlineData("showers")]
    public async Task WeatherCard_TransparentPng(string name)
    {
        var result = await Request("/assets/weather/" + name + ".png");
        Assert.Equal("weather-icon", result.Headers["X-CityVille-Asset"].ToString());
        using var b = SKBitmap.Decode(((MemoryStream)result.Body).ToArray());
        Assert.Equal(64, b.Width);
        Assert.Equal(64, b.Height);
        Assert.Equal(0, b.GetPixel(0, 0).Alpha);
        Assert.Equal(255, b.GetPixel(32, 29).Alpha);
    }

    [Fact]
    public async Task WeatherNotice_LocalUmbrellaYieldsToOriginal()
    {
        WriteIcon("assets/weather/viral_weather_umbrella_red_75x75.png", 75);
        const string notice = "assets/weather/toaster-pic.png";
        var result = await Request("/" + notice);
        Assert.Equal("weather-umbrella", result.Headers["X-CityVille-Asset"].ToString());
        WriteIcon(notice, 64);
        var restored = await Request("/" + notice);
        Assert.Equal("case-recovered", restored.Headers["X-CityVille-Asset"].ToString());
    }

    [Fact]
    public async Task OriginalWeatherLayout_WinsAndOtherXmlRemainsMissing()
    {
        const string file = "assets/flyfish/WeatherStation.xml";
        Directory.CreateDirectory(Path.Combine(_root, "assets", "flyfish"));
        File.WriteAllText(Path.Combine(_root, file), "<AsWingUI/>");
        var restored = await Request("/" + file);
        Assert.Equal("case-recovered", restored.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal(404, (await Request("/assets/flyfish/unknown.xml")).StatusCode);
    }

    [Fact]
    public void ForecastHint_IsScopedToSpanish()
    {
        Assert.Equal("Prepara tus paraguas.", CityVilleDotnet.Api.Resources.DailyDripText.For("es_ES")["Dialogs"]["weather-hint-showers"]);
        Assert.False(CityVilleDotnet.Api.Resources.DailyDripText.For("en_US")["Dialogs"].ContainsKey("weather-hint-showers"));
    }

    [Theory]
    [InlineData("feed_quests/viral_leotard_burst.png", "missions/viral_leotard_burst.png", 90, 90)]
    [InlineData("crops/plot_rosespink/plot_rosespink_adult_ALL.png", "crops/wheat/plot_rosespink_adult_ALL.png", 94, 60)]
    [InlineData("NPC/embassynpc/SE_Metropolis_man_wave_26x36.png", "downtown/NPC/NPC_peeps/man/SE_Metropolis_man_wave_26x36.png", 104, 108)]
    public async Task RelocatedFiles_MustMatchDeclaredSizeAndYieldToOriginal(string path, string source, int w, int h)
    {
        var url = "/assets/" + path;
        var donor = "assets/" + source;
        Sprite(donor, w - 1, h);
        Assert.NotEqual("audited-archive-alias", (await Request(url)).Headers["X-CityVille-Asset"].ToString());
        Sprite(donor, w, h);
        var result = await Request(url);
        Assert.Equal("audited-archive-alias", result.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal(File.ReadAllBytes(Path.Combine(_root, donor)), ((MemoryStream)result.Body).ToArray());
        Sprite("assets/" + path, 48, 48);
        Assert.Equal("case-recovered", (await Request(url)).Headers["X-CityVille-Asset"].ToString());
    }

    [Theory]
    [InlineData("toaster/edgar", "dialogs/toaster_edgar", 66, 83, 66, 83)]
    [InlineData("dialogs/toaster_architect", "missions/architect_94", 94, 132, 94, 94)]
    [InlineData("dialogs/toasterSam", "missions/citysam_94", 94, 132, 94, 94)]
    [InlineData("dialogs/toaster_Sam2", "missions/citysam02_94", 94, 132, 94, 94)]
    [InlineData("missions/TrainNew_icon", "missions/generic_train_icon", 64, 64, 64, 64)]
    [InlineData("missions/build_train1_station_icon", "train/trainstation/train_station_2_upgrade/train_station_2_upgrade_icon", 75, 75, 64, 64)]
    [InlineData("missions/train2_station2_icon", "train/trainstation/train_station_3_upgrade/train_station_3_upgrade_icon", 75, 75, 64, 64)]
    [InlineData("dialogs/train/train_quest_60x82", "dialogs/train/train_quest", 128, 64, 120, 82)]
    public async Task Notices_CheckSourceAndKeepSignalCellsSeparate(string path, string source, int sw, int sh, int w, int h)
    {
        var url = "/assets/" + path + ".png";
        var donor = "assets/" + source + ".png";
        Sprite(donor, sw - 1, sh);
        Assert.NotEqual("notice-adapted", (await Request(url)).Headers["X-CityVille-Asset"].ToString());
        Sprite(donor, sw, sh);
        var result = await Request(url);
        Assert.Equal("notice-adapted", result.Headers["X-CityVille-Asset"].ToString());
        using var image = SKBitmap.Decode(((MemoryStream)result.Body).ToArray());
        Assert.Equal((w, h), (image.Width, image.Height));
        Assert.Equal(SKColors.Red, image.GetPixel(w / 4, h / 2));
        Assert.Equal(SKColors.Blue, image.GetPixel(w * 3 / 4, h / 2));
        if (w == 120)
        {
            Assert.Equal(0, image.GetPixel(20, 10).Alpha);
            Assert.Equal(0, image.GetPixel(80, 71).Alpha);
            Assert.Equal(SKColors.Red, image.GetPixel(59, 40));
            Assert.Equal(SKColors.Blue, image.GetPixel(60, 40));
        }
        var head = await Request(url, method: "HEAD");
        Assert.Equal(result.Body.Length, head.ContentLength);
        Assert.Equal(0, head.Body.Length);
        Sprite(url.TrimStart('/'), 32, 32);
        Assert.Equal("case-recovered", (await Request(url)).Headers["X-CityVille-Asset"].ToString());
    }

    [Theory]
    [InlineData("dirt/dirtroad01_SW", "city09_SW", 8)]
    [InlineData("dirt/dirtroad01_NW", "city09_NW", 1)]
    [InlineData("dirt/dirtroad02_NW", "city02_NW", 6)]
    [InlineData("dirt/dirtroad02_SW", "city02_SW", 3)]
    [InlineData("dirt/dirtroad03_NE", "city03_NE", 15)]
    [InlineData("dirt/dirtroad04_SE", "city04_SE", 5)]
    [InlineData("dirt/dirtroad04-2_SW", "city04_SW", 10)]
    [InlineData("dirt/dirtroad05_SE", "city05_SE", 11)]
    public async Task EarthConnections_FollowXmlRole(string name, string source, int edges)
    {
        var url = "/assets/road/" + name + ".png";
        Sprite("assets/road/city/" + source + ".png", 120, 61);
        var result = await Request(url);
        Assert.Equal("road-material", result.Headers["X-CityVille-Asset"].ToString());
        using var image = SKBitmap.Decode(((MemoryStream)result.Body).ToArray());
        Assert.Equal((120, 61), (image.Width, image.Height));
        foreach (var (x, y, bit) in new[] { (35, 18, 1), (85, 18, 2), (85, 42, 4), (35, 42, 8) })
            Assert.Equal((edges & bit) != 0, image.GetPixel(x, y).Alpha > 0);
        Assert.True(image.GetPixel(60, 30).Red > image.GetPixel(60, 30).Blue);
        var head = await Request(url, method: "HEAD");
        Assert.Equal(0, head.Body.Length);
        Assert.Equal(result.Body.Length, head.ContentLength);
        Sprite(url.TrimStart('/'), 120, 61);
        Assert.Equal("case-recovered", (await Request(url)).Headers["X-CityVille-Asset"].ToString());
    }

    [Theory]
    [InlineData("dirt/dirtroad07_SE", "city07_NW", 75, 38, 30, 10, 90, 10)]
    [InlineData("dirt/dirtroad07_SW", "city07_NE", 75, 38, 90, 10, 30, 10)]
    [InlineData("dirt/dirtroad07_NE", "city07_SW", 72, 36, 30, 44, 90, 10)]
    [InlineData("dirt/dirtroad07_NW", "city07_SE", 74, 37, 90, 44, 30, 10)]
    public async Task RoadOverlay_RebasesTheCityAnchor(string name, string source, int w, int h, int x, int y, int outsideX, int outsideY)
    {
        Sprite("assets/road/city/" + source + ".png", w, h);
        var result = await Request("/assets/road/" + name + ".png");
        Assert.Equal("road-material", result.Headers["X-CityVille-Asset"].ToString());
        using var image = SKBitmap.Decode(((MemoryStream)result.Body).ToArray());
        Assert.Equal((120, 61), (image.Width, image.Height));
        Assert.Equal(255, image.GetPixel(x, y).Alpha);
        Assert.Equal(0, image.GetPixel(outsideX, outsideY).Alpha);
    }

    [Fact]
    public async Task Pavement_OnlyUsesKnownGeometry()
    {
        const string url = "/assets/road/cracked/corner_manhole_n.png";
        const string path = "assets/road/city/city02_NE.png";
        Sprite(path, 119, 61);
        Assert.NotEqual("road-material", (await Request(url)).Headers["X-CityVille-Asset"].ToString());
        Sprite(path, 120, 61);
        Assert.Equal("road-material", (await Request(url)).Headers["X-CityVille-Asset"].ToString());
        Assert.NotEqual("road-material", (await Request(url.Replace("_n.png", "_north.png"))).Headers["X-CityVille-Asset"].ToString());
    }

    private const string Falls = "assets/powerstations/pow_waterfall/";

    [Theory]
    [InlineData("1_SE", 294, 226)]
    [InlineData("2_SW", 282, 218)]
    [InlineData("2_SE", 284, 218)]
    [InlineData("3_SW", 282, 250)]
    [InlineData("3_SE", 282, 250)]
    [InlineData("4_SW", 310, 254)]
    [InlineData("4_SE", 275, 253)]
    public async Task WaterfallTerrain_RequiresRegisteredSourcesAndYieldsToOriginal(string view, int w, int h)
    {
        var target = Falls + "pow_waterfall_level_" + view + ".png";
        Sprite(Falls + "pow_waterfall_level_1_SW.png", 292, 225);
        Assert.NotEqual("waterfall-stage", (await Request("/" + target)).Headers["X-CityVille-Asset"].ToString());
        Sprite(Falls + "pow_waterfall_level_1_SW.png", 292, 226);
        Sprite(Falls + "pow_waterfall_level_5_SW.png", 318, 316);
        Sprite(Falls + "pow_waterfall_level_5_SE.png", 284, 314);
        var result = await Request("/" + target);
        Assert.Equal("waterfall-stage", result.Headers["X-CityVille-Asset"].ToString());
        using var image = SKBitmap.Decode(((MemoryStream)result.Body).ToArray());
        Assert.Equal((w, h), (image.Width, image.Height));
        Assert.Equal(255, image.GetPixel(w / 2, h / 2).Alpha);
        Sprite(target, 20, 30);
        Assert.Equal("case-recovered", (await Request("/" + target)).Headers["X-CityVille-Asset"].ToString());
    }

    [Theory]
    [InlineData("SW", "2_anim_10_62x74", 62, 74, 10)]
    [InlineData("SE", "3_animB_10_44x68", 44, 68, 10)]
    [InlineData("SW", "4_animC_5_60x104", 60, 104, 5)]
    [InlineData("SE", "4_animD_5_32x40", 32, 40, 5)]
    [InlineData("SW", "5_anim_5_28x72", 28, 72, 5)]
    public async Task WaterfallAtlas_RequiresWaterAndKeepsSpareCellsEmpty(string direction, string clip, int w, int h, int n)
    {
        var path = "/" + Falls + direction + "_pow_waterfall_level_" + clip + ".png";
        var source = Falls + "pow_waterfall_level_5_" + direction + ".png";
        Assert.Equal(404, (await Request(path)).StatusCode);
        int sw = direction == "SE" ? 284 : 318, sh = direction == "SE" ? 314 : 316;
        Sprite(source, sw, sh);
        Assert.Equal(404, (await Request(path)).StatusCode);
        using var bmp = new SKBitmap(sw, sh);
        bmp.Erase(SKColors.Turquoise);
        using var image = SKImage.FromBitmap(bmp);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(Path.Combine(_root, source), png.ToArray());
        // Lower terrain is dry except for the final-stage stones at the basin.
        // The shared texture must not project onto its upper bank.
        const string low = Falls + "pow_waterfall_level_1_SW.png";
        Sprite(low, 292, 226);
        if (clip.StartsWith("2_", StringComparison.Ordinal))
        {
            var dry = await Request(path);
            using var clipped = SKBitmap.Decode(((MemoryStream)dry.Body).ToArray());
            Assert.NotNull(clipped);
            for (int y = 0; y < 14; y++)
            for (int x = 0; x < clipped.Width; x++)
                Assert.Equal(0, clipped.GetPixel(x, y).Alpha);
        }
        using var bed = new SKBitmap(292, 226);
        bed.Erase(SKColors.Turquoise);
        using var river = SKImage.FromBitmap(bed);
        using var water = river.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(Path.Combine(_root, low), water.ToArray());
        var response = await Request(path);
        Assert.Equal("waterfall-flow", response.Headers["X-CityVille-Asset"].ToString());
        using var atlas = SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        int columns = n == 10 ? 4 : 3;
        Assert.Equal((columns * w, (columns - 1) * h), (atlas.Width, atlas.Height));
        var frames = new HashSet<string>();
        for (int i = 0; i < columns * (columns - 1); i++)
        {
            var alpha = new byte[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                alpha[y * w + x] = atlas.GetPixel(i % columns * w + x, i / columns * h + y).Alpha;
            Assert.Equal(i < n, alpha.Any(a => a != 0));
            if (i < n) frames.Add(Convert.ToBase64String(alpha));
        }
        Assert.Equal(n, frames.Count);
        var head = await Request(path, method: "HEAD");
        Assert.Equal(0, head.Body.Length);
        Assert.Equal(response.Body.Length, head.ContentLength);
    }

    [Fact]
    public async Task FirstWaterfall_ReflectsEachCellInsteadOfReorderingTheSheet()
    {
        var target = "/" + Falls + "SE_pow_waterfall_level_1_anim_10_60x66.png";
        var model = Falls + "SW_pow_waterfall_level_1_anim_10_60x66.png";
        Sprite(model, 240, 198);
        using var bmp = new SKBitmap(240, 198);
        bmp.Erase(SKColors.Transparent);
        for (int i = 0; i < 10; i++)
            bmp.SetPixel(i % 4 * 60 + 1, i / 4 * 66, new SKColor((byte)(80 + i), 100, 100));
        using var image = SKImage.FromBitmap(bmp);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(Path.Combine(_root, model), png.ToArray());
        var result = await Request(target);
        using var atlas = SKBitmap.Decode(((MemoryStream)result.Body).ToArray());
        for (int i = 0; i < 10; i++)
            Assert.Equal(80 + i, atlas.GetPixel(i % 4 * 60 + 58, i / 4 * 66).Red);
    }

    [Theory]
    [InlineData("assets/downtown/feed_quests/feed_cadence_90.jpg")]
    [InlineData("assets/feed_quests/feed_CVGpincollecting.jpg")]
    [InlineData("assets/feed_quests/feed_area51.jpg")]
    [InlineData("assets/feed_quests/feed_beachvacation.jpg")]
    [InlineData("assets/feed_quests/feed_casino.jpg")]
    [InlineData("assets/feed_quests/feed_cityvillegames.jpg")]
    [InlineData("assets/feed_quests/feed_detective.jpg")]
    [InlineData("assets/feed_quests/feed_dragonCastle.jpg")]
    [InlineData("assets/feed_quests/feed_eurostadium.jpg")]
    [InlineData("assets/feed_quests/feed_farmersMarketElderQuest.jpg")]
    [InlineData("assets/feed_quests/feed_glassfactory04.jpg")]
    [InlineData("assets/feed_quests/feed_gymnastics.jpg")]
    [InlineData("assets/feed_quests/feed_halloweensaga_a.jpg")]
    [InlineData("assets/feed_quests/feed_halloweensaga_b.jpg")]
    [InlineData("assets/feed_quests/feed_halloweensaga_c.jpg")]
    [InlineData("assets/feed_quests/feed_hanginggarden.jpg")]
    [InlineData("assets/feed_quests/feed_jackpot.jpg")]
    [InlineData("assets/feed_quests/feed_lakeFrontNeighborhood.jpg")]
    [InlineData("assets/feed_quests/feed_lakefront.jpg")]
    [InlineData("assets/feed_quests/feed_lakefrontPopSaga.jpg")]
    [InlineData("assets/feed_quests/feed_landfill.jpg")]
    [InlineData("assets/feed_quests/feed_minisaga_transportation.jpg")]
    [InlineData("assets/feed_quests/feed_nationalParks.jpg")]
    [InlineData("assets/feed_quests/feed_nessi.jpg")]
    [InlineData("assets/feed_quests/feed_nessiExpQuest.jpg")]
    [InlineData("assets/feed_quests/feed_newstaffingagency.jpg")]
    [InlineData("assets/feed_quests/feed_sagaAct2Coach.jpg")]
    [InlineData("assets/feed_quests/feed_sagaAct2_hostCVG.jpg")]
    [InlineData("assets/feed_quests/feed_santasleigh.jpg")]
    [InlineData("assets/feed_quests/feed_snowman.jpg")]
    [InlineData("assets/feed_quests/feed_spaceSaver_U.jpg")]
    [InlineData("assets/feed_quests/feed_spaceshipV2ExpQuest_meteor.jpg")]
    [InlineData("assets/feed_quests/feed_spaceshuttle.jpg")]
    [InlineData("assets/feed_quests/feed_subway.jpg")]
    [InlineData("assets/feed_quests/feed_taxis.jpg")]
    [InlineData("assets/feed_quests/feed_timedCore3_celebrate.jpg")]
    [InlineData("assets/feed_quests/feed_timedHighClick.jpg")]
    [InlineData("assets/feed_quests/feed_watercrops.jpg")]
    [InlineData("assets/feed_quests/feed_waterfallpower.jpg")]
    [InlineData("assets/feed_quests/feed_waterpark.jpg")]
    [InlineData("assets/feed_quests/feed_weddingV1.jpg")]
    [InlineData("assets/feed_quests/feed_whaleRescue01.jpg")]
    [InlineData("assets/feed_quests/feed_whaleRescue02.jpg")]
    [InlineData("assets/feed_quests/feed_winterwonderland.jpg")]
    [InlineData("assets/feed_quests/feed_zoningpermitbldg.jpg")]
    [InlineData("assets/feed_quests/frozen_landfill_feed.jpg")]
    [InlineData("assets/feed_quests/passportoffice_feed.jpg")]
    public async Task ReviewedQuestFeed_RequiresSquareJpegAndYieldsToOriginal(string path)
    {
        var bytes = WriteMarketPanel(path, SKEncodedImageFormat.Jpeg, 90, 90);
        var result = await Request("/" + path);
        Assert.Equal(200, result.StatusCode);
        Assert.Equal("image/jpeg", result.ContentType);
        Assert.Equal("generated-local", result.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store", result.Headers.CacheControl.ToString());
        Assert.Equal(bytes, ((MemoryStream)result.Body).ToArray());
        var head = await Request("/" + path, method: "HEAD");
        Assert.Equal((long)bytes.Length, head.ContentLength);
        Assert.Equal(0, head.Body.Length);
        var original = await Request("/" + path, 200);
        Assert.False(original.Headers.ContainsKey("X-CityVille-Asset"));
    }

    [Theory]
    [InlineData("feed_quests/feed_waterfallpower.jpg", false, 90, 90, false)]
    [InlineData("feed_quests/feed_waterfallpower.jpg", true, 89, 90, false)]
    [InlineData("feed_quests/feed_waterfallpower.jpg", true, 90, 91, false)]
    [InlineData("feed_quests/feed_waterfallpower.jpg", true, 90, 90, true)]
    [InlineData("feed_quests/feed_cadence_90.jpg", true, 90, 90, false)]
    [InlineData("downtown/feed_quests/feed_waterfallpower.jpg", true, 90, 90, false)]
    [InlineData("feed_quests/unreviewed.jpg", true, 90, 90, false)]
    public async Task QuestFeed_RejectsInvalidCards(string relative, bool jpeg, int width, int height, bool stale)
    {
        var path = "assets/" + relative;
        WriteMarketPanel(path, jpeg ? SKEncodedImageFormat.Jpeg : SKEncodedImageFormat.Png, width, height, stale);
        var response = await Request("/" + path);
        Assert.NotEqual("generated-local", response.Headers["X-CityVille-Asset"].ToString());
    }

    [Theory]
    [InlineData("assets/roadattractions/panda_balloon/deco_panda_balloon_L1_SW.png", 86, 138)]
    [InlineData("assets/roadattractions/panda_balloon/deco_panda_balloon_L1_SE.png", 86, 138)]
    [InlineData("assets/roadattractions/dialogIcon/deco_panda_balloon_L1_SW.png", 77, 104)]
    [InlineData("assets/missions/panda_balloon1_icon.png", 64, 64)]
    [InlineData("assets/roadattractions/panda_balloon/deco_panda_balloon_L2_SW.png", 96, 154)]
    [InlineData("assets/roadattractions/panda_balloon/deco_panda_balloon_L2_SE.png", 96, 154)]
    [InlineData("assets/roadattractions/dialogIcon/deco_panda_balloon_L2_SW.png", 77, 104)]
    [InlineData("assets/missions/panda_balloon2_icon.png", 64, 64)]
    [InlineData("assets/roadattractions/panda_balloon/deco_panda_balloon_L3_SW.png", 105, 168)]
    [InlineData("assets/roadattractions/panda_balloon/deco_panda_balloon_L3_SE.png", 105, 168)]
    [InlineData("assets/roadattractions/dialogIcon/deco_panda_balloon_L3_SW.png", 77, 104)]
    [InlineData("assets/missions/panda_balloon3_icon.png", 64, 64)]
    [InlineData("assets/roadattractions/panda_balloon/deco_panda_balloon_L4_SW.png", 114, 182)]
    [InlineData("assets/roadattractions/panda_balloon/deco_panda_balloon_L4_SE.png", 114, 182)]
    [InlineData("assets/roadattractions/dialogIcon/deco_panda_balloon_L4_SW.png", 77, 104)]
    [InlineData("assets/districts/dst_equality/dst_equality_civic_lv1_SW.png", 150, 158)]
    [InlineData("assets/districts/dst_equality/dst_equality_civic_lv3_SW.png", 194, 215)]
    [InlineData("assets/districts/dst_equality/dst_equality_civic_lv4_SW.png", 270, 285)]
    [InlineData("assets/districts/dst_equality/dst_equality_business_lv2_SW.png", 256, 204)]
    [InlineData("assets/districts/dst_equality/dst_equality_business_lv3_SW.png", 288, 233)]
    [InlineData("assets/districts/dst_equality/dst_equality_business_lv4_SW.png", 288, 310)]
    [InlineData("assets/districts/dst_equality/dst_equality_resident_lv2_SW.png", 418, 319)]
    [InlineData("assets/districts/dst_equality/dst_equality_resident_lv3_SW.png", 418, 316)]
    [InlineData("assets/districts/dst_equality/dst_equality_resident_lv4_SW_r1_c1.png", 209, 443)]
    [InlineData("assets/districts/dst_equality/dst_equality_resident_lv4_SW_r1_c2.png", 209, 443)]
    [InlineData("assets/districts/dst_equality/dst_equality_base_SW.png", 481, 240)]
    [InlineData("assets/districts/dst_equality/dst_equality_resident_scaf_SW.png", 431, 364)]
    [InlineData("assets/missions/mama_whale1_icon.png", 64, 64)]
    [InlineData("assets/missions/mama_whale2_icon.png", 64, 64)]
    [InlineData("assets/missions/mama_whale3_icon.png", 64, 64)]
    [InlineData("assets/missions/equality_district1_icon.png", 64, 64)]
    [InlineData("assets/missions/equality_district2_icon.png", 64, 64)]
    [InlineData("assets/missions/equality_district3_icon.png", 64, 64)]
    [InlineData("assets/missions/edgar_bridge3_icon.png", 64, 64)]
    [InlineData("assets/missions/edgar_bridge4_icon.png", 64, 64)]
    [InlineData("assets/missions/pilot_cheer.png", 121, 147)]
    [InlineData("assets/missions/universities_NPCcongratulations_louise.png", 120, 161)]
    [InlineData("assets/dialogs/dialogNPC_pilot.png", 167, 223)]
    [InlineData("assets/feed_quests/feed_quest_bridge_04.png", 90, 90)]
    [InlineData("assets/feed_virals/feed_naturalWondersVolcano.jpg", 90, 90)]
    [InlineData("assets/feed_quests/feed_quest_timecapsule02_newspaper.png", 90, 90)]
    public async Task MissionArt_RequiresReviewedSizeAndFormat(string path, int width, int height)
    {
        var format = path.EndsWith(".jpg", StringComparison.Ordinal) ? SKEncodedImageFormat.Jpeg : SKEncodedImageFormat.Png;
        WriteMarketPanel(path, format, width - 1, height);
        Assert.NotEqual("generated-local", (await Request("/" + path)).Headers["X-CityVille-Asset"].ToString());
        WriteMarketPanel(path, format == SKEncodedImageFormat.Png ? SKEncodedImageFormat.Jpeg : SKEncodedImageFormat.Png, width, height);
        Assert.NotEqual("generated-local", (await Request("/" + path)).Headers["X-CityVille-Asset"].ToString());
        WriteMarketPanel(path, format, width, height);
        Assert.Equal("generated-local", (await Request("/" + path)).Headers["X-CityVille-Asset"].ToString());
        Assert.False((await Request("/" + path, 200)).Headers.ContainsKey("X-CityVille-Asset"));
    }

    [Theory]
    [InlineData("/assets/roadattractions/dialogIcon/deco_panda_balloon_L6_SW.png", "assets/roadattractions/panda_balloon/deco_panda_balloon_L5_SW.png", 77, 104)]
    [InlineData("/assets/roadattractions/dialogIcon/deco_labrador_balloon_s6_SW.png", "assets/roadattractions/labrador_balloon/deco_labrador_balloon_s5_SW.png", 77, 104)]
    [InlineData("/assets/roadattractions/dialogIcon/deco_t_rex_balloon_L6_SW.png", "assets/roadattractions/t_rex_balloon/deco_t_rex_balloon_L5_SW.png", 77, 104)]
    [InlineData("/assets/roadattractions/dialogIcon/deco_unicorn_balloon_L6_SW.png", "assets/roadattractions/pink_unicorn_balloon/deco_unicorn_balloon_L5_SW.png", 77, 104)]
    [InlineData("/assets/roadattractions/virals/viral_helium_64x64.png", "assets/roadattractions/virals/viral_helium_75x75_burst.png", 64, 64)]
    [InlineData("/assets/badges/energy_badge.png", "assets/hud/visit_energy_icon.png", 25, 25)]
    [InlineData("/assets/badges/payroll_neighborBadge_collect.png", "assets/effects/rollCall/payroll_guitarPick_rewardBundle.png", 25, 25)]
    [InlineData("/assets/badges/govRun_checkInIcon.png", "assets/effects/rollCall/govRun_checkInIcon.png", 24, 24)]
    [InlineData("/assets/badges/neighborVisit_neighborBadge_socialHelp.png", "assets/missions/handshake_icon.png", 25, 25)]
    [InlineData("/assets/badges/pumpkin_badge_neighbor_card_icon.png", "assets/HalloweenDecoration/Halloween_pumpkin/Halloween_pumpkin_75_icon.png", 25, 25)]
    [InlineData("/assets/badges/train_badge_25x25_icon.png", "assets/train/train_32x32.png", 25, 25)]
    [InlineData("/assets/municipals/mun_clerkoffice/upgrades_clerkoffice_level3.png", "assets/municipals/mun_clerkoffice/mun_clerkoffice_high_SW.png", 104, 79)]
    [InlineData("/assets/municipals/mun_museum/upgrades_museum_level3.png", "assets/municipals/mun_museum/mun_museum_high_SW.png", 104, 103)]
    [InlineData("/assets/municipals/mun_postoffice/upgrades_postOffice_level1.png", "assets/municipals/mun_postoffice/mun_postoffice_SW.png", 104, 73)]
    [InlineData("/assets/spaceShuttle/rocket_fuel_icon.png", "assets/spaceShuttle/rocket_fuel_doober.png", 64, 64)]
    [InlineData("/assets/cityatnight/iconCoins75x75.png", "assets/missions/have_of_coins.png", 75, 75)]
    [InlineData("/assets/cityatnight/iconEnergy75x75.png", "assets/hud/visit_energy_icon.png", 75, 75)]
    [InlineData("/assets/cityatnight/iconGoods75x75.png", "assets/doobers/goods2_doober.png", 75, 75)]
    [InlineData("/assets/cityatnight/iconPermits75x75.png", "assets/leaderboards/rewards/permits.png", 75, 75)]
    [InlineData("/assets/hud/gift_button_ruby.png", "assets/consumables/ruby_mystery_gift_icon.png", 64, 64)]
    [InlineData("/assets/hud/Action_Menu/crate_cursortool_icon.png", "assets/doobers/goods_doober.png", 65, 65)]
    [InlineData("/assets/hud/Action_Menu/premium_crate_cursortool_icon.png", "assets/doobers/premium_goods_doober.png", 65, 65)]
    [InlineData("/assets/feed_virals/viral_ignition_button_90x90.png", "assets/crafting/cars/ignition_button.png", 90, 90)]
    [InlineData("/assets/feed_virals/viral_bucket_seats_90x90.png", "assets/crafting/cars/bucket_seats.png", 90, 90)]
    [InlineData("/assets/feed_virals/viral_off_road_tires_90x90.png", "assets/crafting/cars/off_road_tires.png", 90, 90)]
    [InlineData("/assets/feed_virals/viral_gps_system_90x90.png", "assets/crafting/cars/gps_system.png", 90, 90)]
    public async Task LocalPreview_UsesReviewedSourceAfterMiss(string path, string source, int width, int height)
    {
        var file = Path.Combine(_root, source);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using var bitmap = new SKBitmap(10, 8);
        bitmap.Erase(SKColors.Aqua);
        using var frame = SKImage.FromBitmap(bitmap);
        using var data = frame.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(file, data.ToArray());
        var response = await Request(path);
        var expected = path.StartsWith("/assets/roadattractions/", StringComparison.Ordinal) ? "balloon-art" :
            path.StartsWith("/assets/hud/") || path.StartsWith("/assets/feed_virals/") ? "item-preview" : "neighbor-art";
        Assert.Equal(expected, response.Headers["X-CityVille-Asset"].ToString());
        using var icon = SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.Equal((width, height), (icon.Width, icon.Height));
        Assert.Equal(SKColors.Aqua, icon.GetPixel(width / 2, height / 2));
        Assert.Equal(0, icon.GetPixel(0, 0).Alpha);
        var head = await Request(path, method: "HEAD");
        Assert.Equal(response.ContentLength, head.ContentLength);
        Assert.Equal(0, head.Body.Length);
        Assert.False((await Request(path, 200)).Headers.ContainsKey("X-CityVille-Asset"));
    }

    [Fact]
    public void EqualityResidence_RequiresBothTilesAndPreservesTheSeam()
    {
        const string prefix = "assets/districts/dst_equality/dst_equality_resident_lv4_SW_r1_c";
        const string donor = "assets/residences/res_equality_building02/res_equality_building02_SW.png";
        WriteIcon(donor, 64);
        WriteMarketPanel(prefix + "1.png", SKEncodedImageFormat.Png, 209, 443);
        File.WriteAllText(Path.Combine(_root, "gameSettings.xml"), $"""
            <gameSettings><items><item name="community_level3_district_equality">
              <image name="static" width="418" height="416" direction="ALL">
                <image type="building" url="{prefix}1.png" offsetX="36" offsetY="-27"/>
                <image type="building" url="{prefix}2.png" offsetX="245" offsetY="-27"/>
              </image>
              <gates><gate cost="17"/></gates>
            </item></items></gameSettings>
            """);
        System.Xml.Linq.XDocument ReadSettings() => System.Xml.Linq.XDocument.Load(new MemoryStream(
            CityVilleDotnet.Api.Data.CompatibleGameSettings.Build(_root, NullLogger.Instance)));
        Assert.Equal(donor, ReadSettings().Descendants("image").Single(e => e.Attribute("url") != null).Attribute("url")!.Value);
        WriteIcon(prefix + "2.png", 64);
        var result = ReadSettings();
        var tiles = result.Descendants("image").Where(e => e.Attribute("url") != null).ToArray();
        Assert.Equal(2, tiles.Length);
        Assert.Equal("36", (string?)tiles[0].Attribute("offsetX"));
        Assert.Equal("245", (string?)tiles[1].Attribute("offsetX"));
        Assert.Equal("17", (string?)result.Descendants("gate").Single().Attribute("cost"));
    }

    [Fact]
    public async Task WaterfallPanel_OnlyAcceptsTheReviewedLocalJpeg()
    {
        const string path = "assets/power_station/infographic_waterfallPowerStation_518x269.jpg";
        var dir = Path.Combine(_root, "local-art-v1");
        var file = Path.Combine(dir, path[7..]);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        void Write(int width, SKEncodedImageFormat format)
        {
            using var image = new SKBitmap(width, 269);
            image.Erase(SKColors.Turquoise);
            using var frame = SKImage.FromBitmap(image);
            using var data = frame.Encode(format, 90);
            var bytes = data.ToArray();
            File.WriteAllBytes(file, bytes);
            var sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
            File.WriteAllText(Path.Combine(dir, "manifest.json"), System.Text.Json.JsonSerializer.Serialize(
                new[] { new { path, width, height = 269, sha256, source = "generated-local" } }));
        }
        Write(517, SKEncodedImageFormat.Jpeg);
        Assert.NotEqual("generated-local", (await Request("/" + path)).Headers["X-CityVille-Asset"].ToString());
        Write(518, SKEncodedImageFormat.Png);
        Assert.NotEqual("generated-local", (await Request("/" + path)).Headers["X-CityVille-Asset"].ToString());
        Write(518, SKEncodedImageFormat.Jpeg);
        var result = await Request("/" + path);
        Assert.Equal("generated-local", result.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("image/jpeg", result.ContentType);
    }

    private const string PierPath = "/assets/storage/storage_pier/storage_pier_icon";

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    public async Task PierGateUsesOnlyThePngSibling(string method)
    {
        WriteIcon(PierPath.TrimStart('/') + ".png", 75);
        var file = Path.Combine(_root, PierPath.TrimStart('/'));
        File.WriteAllText(file, "TCSO");
        var bytes = File.ReadAllBytes(file + ".png");
        var result = await Request(PierPath, method: method);
        Assert.Equal(200, result.StatusCode);
        Assert.Equal("image/png", result.ContentType);
        Assert.Equal("pier-icon-png", result.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store", result.Headers.CacheControl.ToString());
        Assert.Equal(bytes.LongLength, result.ContentLength);
        Assert.Equal(method == "HEAD" ? Array.Empty<byte>() : bytes, ((MemoryStream)result.Body).ToArray());
    }

    [Fact]
    public async Task PierGateRejectsMissingOrInvalidData()
    {
        Assert.Equal(404, (await Request(PierPath)).StatusCode);
        WriteIcon(PierPath.TrimStart('/') + ".png", 75);
        var file = Path.Combine(_root, PierPath.TrimStart('/') + ".png");
        File.WriteAllBytes(file, File.ReadAllBytes(file)[..36]);
        Assert.Equal(404, (await Request(PierPath)).StatusCode);
        File.WriteAllText(file, new string('x', 100));
        Assert.Equal(404, (await Request(PierPath)).StatusCode);
    }

    [Theory]
    [InlineData("POST", "", 404)]
    [InlineData("GET", "_other", 404)]
    [InlineData("GET", "", 200)]
    public async Task PierGateRespectsMethodPathAndExistingResponses(string method, string suffix, int status)
    {
        WriteIcon(PierPath.TrimStart('/') + ".png", 75);
        var result = await Request(PierPath + suffix, status, method);
        Assert.Equal(status, result.StatusCode);
        Assert.False(result.Headers.ContainsKey("X-CityVille-Asset"));
    }

    private async Task<HttpResponse> Request(string path, int downstreamStatus = 404, string method = "GET")
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.Method = method;
        context.Response.Body = new MemoryStream();
        var middleware = new FallbackAssetMiddleware(
            ctx => { ctx.Response.StatusCode = downstreamStatus; return Task.CompletedTask; },
            new TestEnvironment { WebRootPath = _root },
            new ConfigurationBuilder().Build(),
            NullLogger<FallbackAssetMiddleware>.Instance);
        await middleware.InvokeAsync(context);
        return context.Response;
    }

    private static void AssertIcon(HttpResponse response, int size)
    {
        using var bitmap = SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.NotNull(bitmap);
        Assert.Equal(size, bitmap!.Width);
        Assert.Equal(size, bitmap.Height);
        Assert.Equal((byte)0, bitmap.GetPixel(0, 0).Alpha);
        Assert.True(bitmap.GetPixel(size / 2, size / 2).Alpha > 0);
    }

    [Theory]
    [InlineData("announce_france.fancyMenShop.jpg")]
    [InlineData("market2_promoPanel.deco_builder_gold.jpg")]
    [InlineData("market2_promoPanel_lakefront_lakeVacationHouse.jpg")]
    [InlineData("market2_promoPanel.german2.jpg")]
    [InlineData("market2_promoPanel.chinaHouseB.jpg")]
    [InlineData("market2_promoPanel.dragonCastle.jpg")]
    [InlineData("market2_promoPane_treasurechest.png")]
    [InlineData("market2_promoPanel.summeradventure.jpg")]
    [InlineData("market2_promoPanel_subwayEntrance.jpg")]
    [InlineData("market2_promoPanel_businessDistrict.jpg")]
    [InlineData("marketCard_growPumpkins.jpg")]
    [InlineData("market2_promoPanel.frenchBundle.png")]
    [InlineData("market2_promoPanel_ambassadorGoals.jpg")]
    [InlineData("market2_promoPanel_MAJORFEATURES_vaultBank2.jpg")]
    [InlineData("market2_promoPanel_fountain.png")]
    [InlineData("market2_promoPanel_kaBoom.jpg")]
    [InlineData("marketCard_roadsideAttractions.jpg")]
    [InlineData("marketcard_toysfortots.jpg")]
    [InlineData("marketcard_airportupgrade.jpg")]
    [InlineData("stJude_promoPanel.jpg")]
    [InlineData("market2_promoPanel_halloweenSale.jpg")]
    [InlineData("marketCard_trickortreat.jpg")]
    [InlineData("promoPanel_remodel.png")]
    [InlineData("market2_halloweenPopGame.jpg")]
    [InlineData("market2_promoPanel.fallClaw.png")]
    [InlineData("market2_promoPanel_disasterRelief.jpg")]
    [InlineData("dollarstoreCard_marketPromoPanel.jpg")]
    [InlineData("marketCard_subscriptionVIP_BLANK.jpg")]
    [InlineData("marketPromo_bestof2012.jpg")]
    [InlineData("playerLove3_marketCard.jpg")]
    [InlineData("playerlove5_marketCard.jpg")]
    [InlineData("market2_promoPanel.winter3.png")]
    public async Task ReviewedMarketPanel_RetainsEncodingAndYieldsToOriginals(string name)
    {
        var path = "assets/market/promo/" + name;
        var jpeg = name.EndsWith(".jpg", StringComparison.Ordinal);
        var format = jpeg ? SKEncodedImageFormat.Jpeg : SKEncodedImageFormat.Png;
        var bytes = WriteMarketPanel(path, format);
        var response = await Request("/" + path);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal(jpeg ? "image/jpeg" : "image/png", response.ContentType);
        Assert.Equal("generated-local", response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
        Assert.Equal(bytes, ((MemoryStream)response.Body).ToArray());
        var head = await Request("/" + path, method: "HEAD");
        Assert.Equal((long)bytes.Length, head.ContentLength);
        Assert.Equal(0, head.Body.Length);
        var restored = await Request("/" + path, 200);
        Assert.False(restored.Headers.ContainsKey("X-CityVille-Asset"));
    }

    [Theory]
    [InlineData("market2_promoPanel.deco_builder_gold.jpg", false, 207, 331, false)]
    [InlineData("market2_promoPanel.deco_builder_gold.jpg", true, 40, 40, false)]
    [InlineData("market2_promoPanel.deco_builder_gold.jpg", true, 207, 331, true)]
    [InlineData("market2_promoPanel.winter3.png", true, 207, 331, false)]
    [InlineData("market2_promoPanel.unreviewed.jpg", true, 207, 331, false)]
    public async Task UnverifiedMarketPanels_DoNotOverrideFallbacks(
        string name, bool jpeg, int width, int height, bool stale)
    {
        var path = "assets/market/promo/" + name;
        WriteMarketPanel(path, jpeg ? SKEncodedImageFormat.Jpeg : SKEncodedImageFormat.Png, width, height, stale);
        var response = await Request("/" + path);
        Assert.NotEqual("generated-local", response.Headers["X-CityVille-Asset"].ToString());
        if (name.Contains("deco_builder", StringComparison.Ordinal))
            Assert.Equal("missing-promo-neutral", response.Headers["X-CityVille-Asset"].ToString());
    }

    private byte[] WriteMarketPanel(string path, SKEncodedImageFormat format, int width = 207,
        int height = 331, bool stale = false)
    {
        var folder = Path.Combine(_root, "local-art-v1");
        var file = Path.Combine(folder, path[7..]);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.Aqua);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        var bytes = data.ToArray();
        var sha256 = stale ? "stale" : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
        File.WriteAllBytes(file, bytes);
        var manifest = new[] { new { path, width, height, sha256, source = "generated-local" } };
        File.WriteAllText(Path.Combine(folder, "manifest.json"), System.Text.Json.JsonSerializer.Serialize(manifest));
        return bytes;
    }


    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Theory]
    [InlineData("assets/power_station/energy_infographic.png")]
    [InlineData("assets/announcements/announce_farming.png")]
    [InlineData("assets/hashed/3f1a07dc069824ce9087e4dcb136c3d4.png")]
    public async Task CacheRecovery_LeavesReplacementFilesAlone(string path)
    {
        var file = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, new byte[128]);
        using var provider = new PhysicalFileProvider(_root);
        var env = new TestEnvironment { WebRootFileProvider = provider };
        var called = false;
        var middleware = new CachedImageRecovery(_ => { called = true; return Task.CompletedTask; }, env);
        var context = new DefaultHttpContext();
        context.Request.Path = "/" + path;
        context.Request.Method = "GET";
        await middleware.InvokeAsync(context);
        Assert.True(called);
        Assert.False(context.Response.Headers.ContainsKey("X-CityVille-Asset"));
    }

    [Theory]
    [InlineData("/assets/residences/res_waterfall_expansion_house01/fountain_38x42.png", "assets/decorations/deco_fountain_anim/fountain_38x42.png")]
    [InlineData("/assets/residences/res_waterfall_expansion_house03/fountain_38x42.png", "assets/decorations/deco_fountain_anim/fountain_38x42.png")]
    [InlineData("/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SE/3D_Holiday_Saga_Aurora_Castle_48_156x128_1_SE.png", "assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_156x128_1_SE.png")]
    [InlineData("/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SE/3D_Holiday_Saga_Aurora_Castle_48_156x128_2_SE.png", "assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_156x128_2_SE.png")]
    [InlineData("/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SE/3D_Holiday_Saga_Aurora_Castle_48_188x140_1_SE.png", "assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_188x140_1_SE.png")]
    [InlineData("/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SE/3D_Holiday_Saga_Aurora_Castle_48_188x140_2_SE.png", "assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_188x140_2_SE.png")]
    [InlineData("/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SE/3D_Holiday_Saga_Aurora_Castle_48_220x136_1_SE.png", "assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_220x136_1_SE.png")]
    [InlineData("/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SE/3D_Holiday_Saga_Aurora_Castle_48_220x136_2_SE.png", "assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_220x136_2_SE.png")]
    [InlineData("/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SW/3D_Holiday_Saga_Aurora_Castle_48_156x128_1_SW.png", "assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_156x128_1_SW.png")]
    [InlineData("/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SW/3D_Holiday_Saga_Aurora_Castle_48_188x140_1_SW.png", "assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_188x140_1_SW.png")]
    [InlineData("/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SW/3D_Holiday_Saga_Aurora_Castle_48_188x140_2_SW.png", "assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_188x140_2_SW.png")]
    [InlineData("/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SW/3D_Holiday_Saga_Aurora_Castle_48_220x136_1_SW.png", "assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_220x136_1_SW.png")]
    [InlineData("/assets//BS0202_PrecinctOffice_Anim_SE_Anim.png", "assets/bldg_mun/Level_2_PrecinctOffice/BS0202_PrecinctOffice_Anim_SE_Anim.png")]
    [InlineData("/assets//BS0202_PrecinctOffice_Anim_SW_Anim.png", "assets/bldg_mun/Level_2_PrecinctOffice/BS0202_PrecinctOffice_Anim_SW_Anim.png")]
    [InlineData("/assets//char_deliveryVan_Move_NE_Anim.png", "assets/NPC/Car_deliveryvan/char_deliveryVan_Move_NE_Anim.png")]
    [InlineData("/assets//char_deliveryVan_Move_NW_Anim.png", "assets/NPC/Car_deliveryvan/char_deliveryVan_Move_NW_Anim.png")]
    [InlineData("/assets//char_deliveryVan_Move_SE_Anim.png", "assets/NPC/Car_deliveryvan/char_deliveryVan_Move_SE_Anim.png")]
    [InlineData("/assets//char_deliveryVan_Move_SW_Anim.png", "assets/NPC/Car_deliveryvan/char_deliveryVan_Move_SW_Anim.png")]
    [InlineData("/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SW/3D_Holiday_Saga_Aurora_Castle_48_156x128_2_SW.png", "assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_156x128_2_SW.png")]
    [InlineData("/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SW/3D_Holiday_Saga_Aurora_Castle_48_220x136_2_SW.png", "assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_220x136_2_SW.png")]
    public async Task ReviewedAtlas_RejectsUnknownSheetAndRespectsOriginal(string path, string src)
    {
        var file = Path.Combine(_root, src);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, new byte[256]);
        Assert.Null(ReviewedAtlases.Find(_root, path));
        var response = await Request(path, 200);
        Assert.False(response.Headers.ContainsKey("X-CityVille-Asset"));
    }

    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "AssetRecoveryTests";
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Theory]
    [InlineData("assets/road/bridge/deco_bridge_upgrade_03/deco_bridge03_104.png", "assets/road/bridge/deco_bridge_upgrade_03/deco_bridge03_icon.png")]
    [InlineData("assets/road/bridge/deco_bridge_upgrade_04/deco_bridge04_104.png", "assets/road/bridge/deco_bridge_upgrade_04/deco_bridge04_icon.png")]
    [InlineData("assets/honeymoonSailboat/mun_marriage_bureau/mun_marriage_bureau_icon104.png", "assets/honeymoonSailboat/mun_marriage_bureau/mun_marriage_bureau_icon75.png")]
    [InlineData("assets/honeymoonSailboat/bus_honeymoon_house/bus_honeymoon_house_icon104.png", "assets/honeymoonSailboat/bus_honeymoon_house/bus_honeymoon_house_icon75.png")]
    [InlineData("assets/municipals/mun_fish_hatchery/mun_fish_hatchery_lv3_104.png", "assets/municipals/mun_fish_hatchery/mun_fish_hatchery_lv3_icon.png")]
    public async Task LabUpgradePortrait_UsesExactSameObjectDonor(string target, string donor)
    {
        WriteIcon(donor, 75);
        var response = await Request("/" + target);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("same-item-thumbnail", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 104);
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task LabBridgePortrait_DoesNotBorrowOtherLevel()
    {
        WriteIcon("assets/road/bridge/deco_bridge_upgrade_04/deco_bridge04_icon.png", 75);
        var response = await Request("/assets/road/bridge/deco_bridge_upgrade_03/deco_bridge03_104.png");
        Assert.Equal("missing-ui-icon", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 104);
    }

    [Fact]
    public async Task LabPortrait_OriginalHasPriority()
    {
        var response = await Request("/assets/road/bridge/deco_bridge_upgrade_03/deco_bridge03_104.png", 200);
        Assert.Equal(200, response.StatusCode);
        Assert.False(response.Headers.ContainsKey("X-CityVille-Asset"));
    }

    [Theory]
    [InlineData("assets/neighborhoods/neig_neighborhood22/neig_neighborhood22_lv4_104.png", "assets/neighborhoods/neig_neighborhood22/neig_neighborhood22_lv4_icon.png")]
    [InlineData("assets/area51/mun_area51/mun_area51_lv1_104.png", "assets/area51/mun_area51/mun_area51_lv1_icon.png")]
    [InlineData("assets/area51/mun_area51/mun_area51_lv2_104.png", "assets/area51/mun_area51/mun_area51_lv2_icon.png")]
    [InlineData("assets/area51/mun_area51/mun_area51_lv3_104.png", "assets/area51/mun_area51/mun_area51_lv3_icon.png")]
    [InlineData("assets/area51/mun_area51/mun_area51_lv4_104.png", "assets/area51/mun_area51/mun_area51_lv4_icon.png")]
    [InlineData("assets/area51/mun_area51/mun_area51_lv6_104.png", "assets/area51/mun_area51/mun_area51_lv6_icon.png")]
    [InlineData("assets/wonders/the_louvre/won_museum_104.png", "assets/wonders/the_louvre/won_museum_icon.png")]
    [InlineData("assets/wonders/sydney_opera/won_operahouse_SW_104.png", "assets/wonders/sydney_opera/won_operahouse_SW_icon.png")]
    [InlineData("assets/municipals/mun_gumdrop_factory/mun_gumdrop_factory_104.png", "assets/municipals/mun_gumdrop_factory/mun_gumdrop_factory_icon.png")]
    public async Task Audited104Portrait_UsesSameObjectArt(string target, string donor)
    {
        WriteIcon(donor, 75);
        var response = await Request("/" + target);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("same-item-thumbnail", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 104);
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task AuditedPortrait_DoesNotOverrideMapArt()
    {
        const string target = "assets/area51/mun_area51/mun_area51_lv1_104.png";
        WriteIcon("assets/area51/mun_area51/mun_area51_lv1_icon.png", 75);
        File.WriteAllText(Path.Combine(_root, "gameSettings.xml"),
            $"<gameSettings><items><item name='test'><image name='static'><image url='{target}' /></image></item></items></gameSettings>");
        var response = await Request("/" + target);
        Assert.Equal(404, response.StatusCode);
    }

    [Fact]
    public async Task AuditedPortrait_OriginalHasPriority()
    {
        var response = await Request("/assets/wonders/the_louvre/won_museum_104.png", 200);
        Assert.Equal(200, response.StatusCode);
        Assert.False(response.Headers.ContainsKey("X-CityVille-Asset"));
    }

    [Theory]
    [InlineData("assets/feed_virals/whale_rescue/viral_whalerescue_spyglass_75x75.png", "assets/feed_virals/whale_rescue/viral_whalerescue_spyglass_64x64.png", 75, "same-item-thumbnail")]
    [InlineData("assets/feed_virals/whale_rescue/viral_whalerescue_clippers_75x75.png", "assets/feed_virals/whale_rescue/viral_whalerescue_clippers_64x64.png", 75, "same-item-thumbnail")]
    [InlineData("assets/feed_virals/whale_rescue/viral_whalerescue_algae_75x75.png", "assets/feed_virals/whale_rescue/viral_whalerescue_algae_64x64.png", 75, "same-item-thumbnail")]
    [InlineData("assets/feed_virals/whale_rescue/viral_whalerescue_salve_75x75.png", "assets/feed_virals/whale_rescue/viral_whalerescue_salve_64x64.png", 75, "same-item-thumbnail")]
    [InlineData("assets/missions/mama_whale1_icon.png", "assets/missions/mama_whale0_icon.png", 64, "same-event-thumbnail")]
    [InlineData("assets/missions/mama_whale2_icon.png", "assets/missions/mama_whale4_icon.png", 64, "same-event-thumbnail")]
    [InlineData("assets/missions/mama_whale3_icon.png", "assets/missions/mama_whale6_icon.png", 64, "same-event-thumbnail")]
    [InlineData("assets/toaster/whaleRescue_toasters_baby01.png", "assets/missions/mama_baby_whale0_icon.png", 75, "same-event-thumbnail")]
    [InlineData("assets/toaster/whaleRescue_toasters_motherSad.png", "assets/missions/mama_whale6_icon.png", 75, "same-event-thumbnail")]
    [InlineData("assets/toaster/whaleRescue_toasters_babyALL.png", "assets/feed_virals/whale_rescue/viral_mama_baby_whale_90x90_burst.png", 75, "same-event-thumbnail")]
    public async Task WhaleRescueUi_UsesAuditedDonorAndMarksProvenance(string target, string donor, int size, string header)
    {
        WriteIcon(donor, 64);
        var response = await Request("/" + target);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal(header, response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
        AssertIcon(response, size);
    }

    [Fact]
    public async Task WhaleRescueUi_OriginalWins()
    {
        var response = await Request("/assets/missions/mama_whale1_icon.png", 200);
        Assert.Equal(200, response.StatusCode);
        Assert.False(response.Headers.ContainsKey("X-CityVille-Asset"));
    }

    [Fact]
    public async Task WhaleRescueUi_MissingDonorIsNeutral()
    {
        var response = await Request("/assets/toaster/whaleRescue_toasters_babyALL.png");
        Assert.Equal("missing-ui-icon", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 75);
    }

    [Fact]
    public async Task WhaleRescueUi_NeverSubstitutesMapAtlas()
    {
        WriteIcon("assets/missions/mama_whale0_icon.png", 64);
        WriteIcon("assets/decorations/deco_whale_rescue_mama/deco_bluewhales_icon.png", 75);
        var response = await Request("/assets/decorations/deco_whale_rescue_mama/deco_whale_rescue_mama_trapped_anim_SW_24_130x104.png");
        Assert.Equal(404, response.StatusCode);
    }

    [Fact]
    public async Task WhaleRescueUi_ExcludesMapArtEvenWhenTargetIsKnown()
    {
        const string target = "assets/missions/mama_whale1_icon.png";
        WriteIcon("assets/missions/mama_whale0_icon.png", 64);
        File.WriteAllText(Path.Combine(_root, "gameSettings.xml"),
            $"<gameSettings><items><item name='test'><image name='static'><image url='{target}' /></image></item></items></gameSettings>");
        var response = await Request("/" + target);
        Assert.Equal(404, response.StatusCode);
    }

    private const string MissingMamaAtlas="/assets/decorations/deco_whale_rescue_mama/deco_whale_rescue_mama_trapped_anim_SW_24_130x104.png";
    private void WriteBabyAtlas()
    {
        var path=Path.Combine(_root,"assets/decorations/deco_whale_rescue_baby/deco_wahle_rescue_baby_happy_SW_30_68x48.png");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var bitmap=new SKBitmap(408,240);
        bitmap.Erase(SKColors.Blue);
        using var image=SKImage.FromBitmap(bitmap);
        using var data=image.Encode(SKEncodedImageFormat.Png,100);
        File.WriteAllBytes(path,data.ToArray());
    }

    [Fact]
    public async Task WhaleAtlasFallback_UsesBabyWhenOriginalMissing()
    {
        WriteBabyAtlas();
        var response=await Request(MissingMamaAtlas);
        Assert.Equal(200,response.StatusCode);
        Assert.Equal("reconstructed-whale-atlas",response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store",response.Headers.CacheControl.ToString());
        using var bitmap=SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.Equal(780,bitmap.Width);
        Assert.Equal(416,bitmap.Height);
    }

    [Fact]
    public async Task WhaleAtlasFallback_OriginalResponseWins()
    {
        WriteBabyAtlas();
        var response=await Request(MissingMamaAtlas,200);
        Assert.False(response.Headers.ContainsKey("X-CityVille-Asset"));
        Assert.Equal(0,response.Body.Length);
    }

    [Fact]
    public async Task WhaleAtlasFallback_MissingDonorDoesNotUseGenericImage()
    {
        WriteIcon("assets/decorations/deco_whale_rescue_mama/deco_bluewhales_icon.png",75);
        var response=await Request(MissingMamaAtlas);
        Assert.Equal(404,response.StatusCode);
        Assert.Equal("missing-whale-atlas",response.Headers["X-CityVille-Asset"].ToString());
    }
}
