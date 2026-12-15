using CityVilleDotnet.Api.Data;
using System.Xml.Linq;
using Xunit;

namespace CityVilleDotnet.Test.Integration;

public class LocalArtworkTests
{
    [Theory]
    [InlineData("assets/lakefront/effects/lakefront_clouds_fog1.png", 264, 151)]
    [InlineData("assets/lakefront/effects/lakefront_clouds_fog2.png", 242, 122)]
    [InlineData("assets/bases/base_swamp/swamptile_3x3.png", 121, 65)]
    [InlineData("assets/bases/base_swamp/swamptile_4x4.png", 161, 85)]
    [InlineData("assets/bases/base_swamp/swamptile_5x5.png", 201, 105)]
    [InlineData("assets/kaboom/deco_kaboom_big_ledge_steps/deco_kaboom_big_ledge_steps_SW.png", 78, 76)]
    [InlineData("assets/kaboom/deco_kaboom_big_ledge_steps/deco_kaboom_big_ledge_steps_SE.png", 76, 76)]
    [InlineData("assets/kaboom/deco_kaboom_double_wavy_slide/deco_kaboom_double_wavy_slide_SW.png", 114, 90)]
    [InlineData("assets/kaboom/deco_kaboom_double_wavy_slide/deco_kaboom_double_wavy_slide_SE.png", 98, 90)]
    [InlineData("assets/kaboom/deco_kaboom_monkey_bars/deco_kaboom_monkeybars_SW.png", 96, 80)]
    [InlineData("assets/kaboom/deco_kaboom_monkey_bars/deco_kaboom_monkeybars_SE.png", 116, 80)]
    public void MapLayer_RequiresExactReviewedPathAndGeometry(string path, int width, int height)
    {
        Assert.True(LocalArtwork.ReviewedPath(path));
        Assert.False(LocalArtwork.ReviewedPath(path.Replace(".png", "_anim_20_64x64.png")));
        Assert.False(LocalArtwork.ReviewedPath(path.Replace("assets/", "assets/../")));
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var folder = Path.Combine(root.FullName, "local-art-v1");
            var file = Path.Combine(folder, path[7..]);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            void Write(int w, SkiaSharp.SKEncodedImageFormat format)
            {
                using var bitmap = new SkiaSharp.SKBitmap(w, height);
                bitmap.Erase(SkiaSharp.SKColors.Aqua);
                using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
                using var data = image.Encode(format, 95);
                var bytes = data.ToArray();
                File.WriteAllBytes(file, bytes);
                var sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
                var manifest = new[] { new { path, width = w, height, sha256, source = "generated-local" } };
                File.WriteAllText(Path.Combine(folder, "manifest.json"), System.Text.Json.JsonSerializer.Serialize(manifest));
            }
            var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;
            Write(width, SkiaSharp.SKEncodedImageFormat.Png);
            Assert.Equal(file, LocalArtwork.Index(root.FullName, logger)["/" + path]);
            Write(width + 1, SkiaSharp.SKEncodedImageFormat.Png);
            Assert.Empty(LocalArtwork.Index(root.FullName, logger));
            Write(width, SkiaSharp.SKEncodedImageFormat.Jpeg);
            Assert.Empty(LocalArtwork.Index(root.FullName, logger));
        }
        finally { root.Delete(true); }
    }


    [Theory]
    [InlineData("N_tilde")]
    [InlineData("C_breve")]
    [InlineData("A_circonflex")]
    [InlineData("I2")]
    [InlineData("OE")]
    [InlineData("Y_umlaut")]
    public void SignEditor_OnlyAllowsKnownTitleSprites(string token)
    {
        var stem = "assets/citysign/UI_letters/HWsign_title_" + token;
        Assert.True(LocalArtwork.ReviewedPath(stem + "_SW.png"));
        Assert.False(LocalArtwork.ReviewedPath(stem + "_SE.png"));
        Assert.False(LocalArtwork.ReviewedPath(stem + "_anim_SW.png"));
        Assert.False(LocalArtwork.ReviewedPath(stem + "_unknown_SW.png"));
    }

    [Theory]
    [InlineData("assets/missions/chefville4_icon.png")]
    [InlineData("assets/missions/monorail3_icon.png")]
    [InlineData("assets/missions/researcher5_icon.png")]
    [InlineData("assets/missions/shrink_ray3_icon.png")]
    [InlineData("assets/missions/subway_station3_icon.png")]
    [InlineData("assets/missions/swim_center3_icon.png")]
    [InlineData("assets/missions/theme_park3_icon.png")]
    [InlineData("assets/decorations/deco_nightlamp_b/deco_nightlamp_b_on_SE.png")]
    [InlineData("assets/decorations/deco_nightlamp_c/deco_nightlamp_c_off_SW.png")]
    [InlineData("assets/powerstations/pow_dam3/new_dam_final_stage_SW.png")]
    [InlineData("assets/environment/night/powerstations/pow_dam3/new_dam_final_stage_SW.png")]
    [InlineData("assets/missions/nameyourcity_icon.png")]
    [InlineData("assets/missions/collect_hotel_icon.png")]
    [InlineData("assets/feed_quests/feed_quest_q3_moreedgar01.png")]
    [InlineData("assets/feed_quests/feed_quest_q3_moreedgar02.png")]
    [InlineData("assets/feed_quests/feed_quest_q3_moreedgar03.png")]
    [InlineData("assets/feed_quests/feed_quest_q3_moreedgar04.png")]
    [InlineData("assets/effects/guitar_pick_icons/upgrade_airport1_guitar_pick.png")]
    [InlineData("assets/effects/guitar_pick_icons/expansion_2013_guitarpick.png")]
    [InlineData("assets/effects/guitar_pick_icons/sad_polar_bear_guitar_pick.png")]
    [InlineData("assets/effects/guitar_pick_icons/santaSleigh_sleigh_guitar_pick.png")]
    [InlineData("assets/gondola/place_track_polarExpress_guitar_pick.png")]
    [InlineData("assets/missions/newYearsResolution_icon/new_years_resolution_rhs_icon.png")]
    [InlineData("assets/missions/city_at_night_saga3_0_icon.png")]
    [InlineData("assets/nyegift/gifting_event_rhs_icon.png")]
    public void OnlyReviewedStaticMarkersAreEnabled(string path)
    {
        Assert.True(LocalArtwork.ReviewedPath(path));
        Assert.False(LocalArtwork.ReviewedPath(path.Replace(".png", "_anim_15_28x28.png")));
        Assert.False(LocalArtwork.ReviewedPath(path.Replace("assets/", "assets/../")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RemoveOnlyUnavailableReviewedEffects(bool present)
    {
        const string atlas = "assets/keys/key_land_hillside/SW_key_hillside_animA_30_66x138.png";
        var doc = XDocument.Parse($"""
            <item><hotspots/><image name="static">
              <image className="AnimatedBitmap"><asset url="{atlas}"/></image>
              <image className="AnimatedBitmap"><asset url="assets/other.png"/></image>
              <image url="assets/keys/key_land_hillside/key_hillside_base_SW.png"/>
            </image></item>
            """);
        LocalArtwork.FilterMissingEffects(doc, present ? [atlas] : []);
        Assert.Equal(present ? 2 : 1, doc.Descendants("asset").Count());
        Assert.Single(doc.Descendants("hotspots"));
        Assert.Contains(doc.Descendants("image"), i => i.Attribute("url") != null);
    }
}
