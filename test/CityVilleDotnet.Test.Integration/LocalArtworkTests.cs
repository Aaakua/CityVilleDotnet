using CityVilleDotnet.Api.Data;
using System.Xml.Linq;
using Xunit;

namespace CityVilleDotnet.Test.Integration;

public class LocalArtworkTests
{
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
