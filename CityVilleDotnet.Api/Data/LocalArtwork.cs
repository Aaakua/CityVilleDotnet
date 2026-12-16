using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace CityVilleDotnet.Api.Data;

// The private atlas is optional. Index only the reviewed families, never generic assets.
public static class LocalArtwork
{
    private sealed record Sprite(string path, int width, int height, string sha256, string source);

    private const string WaterfallPanel = "assets/power_station/infographic_waterfallPowerStation_518x269.jpg";

    private static bool QuestFeedCard(string path) =>
        path is "assets/downtown/feed_quests/feed_cadence_90.jpg" or
                "assets/feed_quests/feed_CVGpincollecting.jpg" or
                "assets/feed_quests/feed_area51.jpg" or
                "assets/feed_quests/feed_beachvacation.jpg" or
                "assets/feed_quests/feed_casino.jpg" or
                "assets/feed_quests/feed_cityvillegames.jpg" or
                "assets/feed_quests/feed_detective.jpg" or
                "assets/feed_quests/feed_dragonCastle.jpg" or
                "assets/feed_quests/feed_eurostadium.jpg" or
                "assets/feed_quests/feed_farmersMarketElderQuest.jpg" or
                "assets/feed_quests/feed_glassfactory04.jpg" or
                "assets/feed_quests/feed_gymnastics.jpg" or
                "assets/feed_quests/feed_halloweensaga_a.jpg" or
                "assets/feed_quests/feed_halloweensaga_b.jpg" or
                "assets/feed_quests/feed_halloweensaga_c.jpg" or
                "assets/feed_quests/feed_hanginggarden.jpg" or
                "assets/feed_quests/feed_jackpot.jpg" or
                "assets/feed_quests/feed_lakeFrontNeighborhood.jpg" or
                "assets/feed_quests/feed_lakefront.jpg" or
                "assets/feed_quests/feed_lakefrontPopSaga.jpg" or
                "assets/feed_quests/feed_landfill.jpg" or
                "assets/feed_quests/feed_minisaga_transportation.jpg" or
                "assets/feed_quests/feed_nationalParks.jpg" or
                "assets/feed_quests/feed_nessi.jpg" or
                "assets/feed_quests/feed_nessiExpQuest.jpg" or
                "assets/feed_quests/feed_newstaffingagency.jpg" or
                "assets/feed_quests/feed_sagaAct2Coach.jpg" or
                "assets/feed_quests/feed_sagaAct2_hostCVG.jpg" or
                "assets/feed_quests/feed_santasleigh.jpg" or
                "assets/feed_quests/feed_snowman.jpg" or
                "assets/feed_quests/feed_spaceSaver_U.jpg" or
                "assets/feed_quests/feed_spaceshipV2ExpQuest_meteor.jpg" or
                "assets/feed_quests/feed_spaceshuttle.jpg" or
                "assets/feed_quests/feed_subway.jpg" or
                "assets/feed_quests/feed_taxis.jpg" or
                "assets/feed_quests/feed_timedCore3_celebrate.jpg" or
                "assets/feed_quests/feed_timedHighClick.jpg" or
                "assets/feed_quests/feed_watercrops.jpg" or
                "assets/feed_quests/feed_waterfallpower.jpg" or
                "assets/feed_quests/feed_waterpark.jpg" or
                "assets/feed_quests/feed_weddingV1.jpg" or
                "assets/feed_quests/feed_whaleRescue01.jpg" or
                "assets/feed_quests/feed_whaleRescue02.jpg" or
                "assets/feed_quests/feed_winterwonderland.jpg" or
                "assets/feed_quests/feed_zoningpermitbldg.jpg" or
                "assets/feed_quests/frozen_landfill_feed.jpg" or
                "assets/feed_quests/passportoffice_feed.jpg";

    private static bool MarketCard(string path) =>
        path is "assets/market/promo/announce_france.fancyMenShop.jpg" or
                "assets/market/promo/market2_promoPanel.deco_builder_gold.jpg" or
                "assets/market/promo/market2_promoPanel_lakefront_lakeVacationHouse.jpg" or
                "assets/market/promo/market2_promoPanel.german2.jpg" or
                "assets/market/promo/market2_promoPanel.chinaHouseB.jpg" or
                "assets/market/promo/market2_promoPanel.dragonCastle.jpg" or
                "assets/market/promo/market2_promoPane_treasurechest.png" or
                "assets/market/promo/market2_promoPanel.summeradventure.jpg" or
                "assets/market/promo/market2_promoPanel_subwayEntrance.jpg" or
                "assets/market/promo/market2_promoPanel_businessDistrict.jpg" or
                "assets/market/promo/marketCard_growPumpkins.jpg" or
                "assets/market/promo/market2_promoPanel.frenchBundle.png" or
                "assets/market/promo/market2_promoPanel_ambassadorGoals.jpg" or
                "assets/market/promo/market2_promoPanel_MAJORFEATURES_vaultBank2.jpg" or
                "assets/market/promo/market2_promoPanel_fountain.png" or
                "assets/market/promo/market2_promoPanel_kaBoom.jpg" or
                "assets/market/promo/marketCard_roadsideAttractions.jpg" or
                "assets/market/promo/marketcard_toysfortots.jpg" or
                "assets/market/promo/marketcard_airportupgrade.jpg" or
                "assets/market/promo/stJude_promoPanel.jpg" or
                "assets/market/promo/market2_promoPanel_halloweenSale.jpg" or
                "assets/market/promo/marketCard_trickortreat.jpg" or
                "assets/market/promo/promoPanel_remodel.png" or
                "assets/market/promo/market2_halloweenPopGame.jpg" or
                "assets/market/promo/market2_promoPanel.fallClaw.png" or
                "assets/market/promo/market2_promoPanel_disasterRelief.jpg" or
                "assets/market/promo/dollarstoreCard_marketPromoPanel.jpg" or
                "assets/market/promo/marketCard_subscriptionVIP_BLANK.jpg" or
                "assets/market/promo/marketPromo_bestof2012.jpg" or
                "assets/market/promo/playerLove3_marketCard.jpg" or
                "assets/market/promo/playerlove5_marketCard.jpg" or
                "assets/market/promo/market2_promoPanel.winter3.png";

    private static (int Width, int Height)? MissionArt(string path) => path switch
    {
        "assets/roadattractions/panda_balloon/deco_panda_balloon_L1_SW.png" => (86, 138),
        "assets/roadattractions/panda_balloon/deco_panda_balloon_L1_SE.png" => (86, 138),
        "assets/roadattractions/dialogIcon/deco_panda_balloon_L1_SW.png" => (77, 104),
        "assets/missions/panda_balloon1_icon.png" => (64, 64),
        "assets/roadattractions/panda_balloon/deco_panda_balloon_L2_SW.png" => (96, 154),
        "assets/roadattractions/panda_balloon/deco_panda_balloon_L2_SE.png" => (96, 154),
        "assets/roadattractions/dialogIcon/deco_panda_balloon_L2_SW.png" => (77, 104),
        "assets/missions/panda_balloon2_icon.png" => (64, 64),
        "assets/roadattractions/panda_balloon/deco_panda_balloon_L3_SW.png" => (105, 168),
        "assets/roadattractions/panda_balloon/deco_panda_balloon_L3_SE.png" => (105, 168),
        "assets/roadattractions/dialogIcon/deco_panda_balloon_L3_SW.png" => (77, 104),
        "assets/missions/panda_balloon3_icon.png" => (64, 64),
        "assets/roadattractions/panda_balloon/deco_panda_balloon_L4_SW.png" => (114, 182),
        "assets/roadattractions/panda_balloon/deco_panda_balloon_L4_SE.png" => (114, 182),
        "assets/roadattractions/dialogIcon/deco_panda_balloon_L4_SW.png" => (77, 104),
        "assets/districts/dst_equality/dst_equality_civic_lv1_SW.png" => (150, 158),
        "assets/districts/dst_equality/dst_equality_civic_lv3_SW.png" => (194, 215),
        "assets/districts/dst_equality/dst_equality_civic_lv4_SW.png" => (270, 285),
        "assets/districts/dst_equality/dst_equality_business_lv2_SW.png" => (256, 204),
        "assets/districts/dst_equality/dst_equality_business_lv3_SW.png" => (288, 233),
        "assets/districts/dst_equality/dst_equality_business_lv4_SW.png" => (288, 310),
        "assets/districts/dst_equality/dst_equality_resident_lv2_SW.png" => (418, 319),
        "assets/districts/dst_equality/dst_equality_resident_lv3_SW.png" => (418, 316),
        "assets/districts/dst_equality/dst_equality_resident_lv4_SW_r1_c1.png" => (209, 443),
        "assets/districts/dst_equality/dst_equality_resident_lv4_SW_r1_c2.png" => (209, 443),
        "assets/districts/dst_equality/dst_equality_base_SW.png" => (481, 240),
        "assets/districts/dst_equality/dst_equality_resident_scaf_SW.png" => (431, 364),
        "assets/missions/mama_whale1_icon.png" => (64, 64),
        "assets/missions/mama_whale2_icon.png" => (64, 64),
        "assets/missions/mama_whale3_icon.png" => (64, 64),
        "assets/missions/equality_district1_icon.png" => (64, 64),
        "assets/missions/equality_district2_icon.png" => (64, 64),
        "assets/missions/equality_district3_icon.png" => (64, 64),
        "assets/missions/edgar_bridge3_icon.png" => (64, 64),
        "assets/missions/edgar_bridge4_icon.png" => (64, 64),
        "assets/missions/pilot_cheer.png" => (121, 147),
        "assets/missions/universities_NPCcongratulations_louise.png" => (120, 161),
        "assets/dialogs/dialogNPC_pilot.png" => (167, 223),
        "assets/feed_quests/feed_quest_bridge_04.png" => (90, 90),
        "assets/feed_virals/feed_naturalWondersVolcano.jpg" => (90, 90),
        "assets/feed_quests/feed_quest_timecapsule02_newspaper.png" => (90, 90),
        _ => null
    };

    private static bool ValidCard(Sprite entry, byte[] bytes)
    {
        var size = MissionArt(entry.path) ?? (entry.path == TimeCapsuleLetter.Blank ? (450, 350) :
            entry.path == WaterfallPanel ? (518, 269) :
            QuestFeedCard(entry.path) ? (90, 90) : (207, 331));
        if ((entry.width, entry.height) != size) return false;
        using var codec = SkiaSharp.SKCodec.Create(new MemoryStream(bytes));
        var format = entry.path.EndsWith(".jpg", StringComparison.Ordinal)
            ? SkiaSharp.SKEncodedImageFormat.Jpeg
            : SkiaSharp.SKEncodedImageFormat.Png;
        return codec is not null && codec.EncodedFormat == format &&
               codec.Info.Width == entry.width && codec.Info.Height == entry.height;
    }


    // These are individual static layers. Parent image dimensions can describe
    // a complete building, so keep the reviewed geometry of each layer here.
    private static (int Width, int Height)? MapLayer(string path) => path switch
    {
        "assets/lakefront/effects/lakefront_clouds_fog1.png" => (264, 151),
        "assets/lakefront/effects/lakefront_clouds_fog2.png" => (242, 122),
        "assets/bases/base_swamp/swamptile_3x3.png" => (121, 65),
        "assets/bases/base_swamp/swamptile_4x4.png" => (161, 85),
        "assets/bases/base_swamp/swamptile_5x5.png" => (201, 105),
        "assets/kaboom/deco_kaboom_big_ledge_steps/deco_kaboom_big_ledge_steps_SW.png" => (78, 76),
        "assets/kaboom/deco_kaboom_big_ledge_steps/deco_kaboom_big_ledge_steps_SE.png" => (76, 76),
        "assets/kaboom/deco_kaboom_double_wavy_slide/deco_kaboom_double_wavy_slide_SW.png" => (114, 90),
        "assets/kaboom/deco_kaboom_double_wavy_slide/deco_kaboom_double_wavy_slide_SE.png" => (98, 90),
        "assets/kaboom/deco_kaboom_monkey_bars/deco_kaboom_monkeybars_SW.png" => (96, 80),
        "assets/kaboom/deco_kaboom_monkey_bars/deco_kaboom_monkeybars_SE.png" => (116, 80),
        _ => null
    };


    internal static bool ReviewedPath(string path) =>
        MapLayer(path) is not null ||
        MissionArt(path) != null || path == TimeCapsuleLetter.Blank || path == WaterfallPanel || QuestFeedCard(path) || MarketCard(path) ||
        path is "assets/missions/nameyourcity_icon.png" or
                "assets/missions/collect_hotel_icon.png" or
                "assets/feed_quests/feed_quest_q3_moreedgar01.png" or
                "assets/feed_quests/feed_quest_q3_moreedgar02.png" or
                "assets/feed_quests/feed_quest_q3_moreedgar03.png" or
                "assets/feed_quests/feed_quest_q3_moreedgar04.png" ||
        Regex.IsMatch(path, @"\Aassets/citysign/UI_letters/HWsign_title_(?:[A-Z]|AE|OE|I2|A_(?:acute|circonflex|grave|tilde|umlaut)|C_(?:breve|cedilla)|[EIU]_(?:acute|circumflex|grave|umlaut)|N_tilde|O_(?:acute|circumflex|grave|tilde|umlaut)|S_cedilla|Y_umlaut)_SW\.png\z") ||
        Regex.IsMatch(path, @"\Aassets/missions/(?:chefville[1-4]|monorail[0-3]|researcher[3-5]|shrink_ray[0-3]|subway_station[1-3]|swim_center[0-3]|theme_park[1-3])_icon\.png\z") ||
        Regex.IsMatch(path, @"\Aassets/decorations/deco_nightlamp_([bc])/deco_nightlamp_\1_(?:off|on)_(?:SW|SE)\.png\z") ||
        path is "assets/powerstations/pow_dam3/new_dam_final_stage_SW.png" or
                "assets/environment/night/powerstations/pow_dam3/new_dam_final_stage_SW.png" or
                "assets/effects/guitar_pick_icons/upgrade_airport1_guitar_pick.png" or
                "assets/effects/guitar_pick_icons/expansion_2013_guitarpick.png" or
                "assets/effects/guitar_pick_icons/sad_polar_bear_guitar_pick.png" or
                "assets/effects/guitar_pick_icons/santaSleigh_sleigh_guitar_pick.png" or
                "assets/gondola/place_track_polarExpress_guitar_pick.png" or
                "assets/missions/newYearsResolution_icon/new_years_resolution_rhs_icon.png" or
                "assets/missions/city_at_night_saga3_0_icon.png" or
                "assets/nyegift/gifting_event_rhs_icon.png" ||
        Regex.IsMatch(path, @"\Aassets/(?:keys/key_land_hillside/|citysign/(?:letters/)?|malls/mall_solar/|broadway/bro_broadway01/|missions/broadway_theatre3_)[A-Za-z0-9_]+\.png\z") ||
        Regex.IsMatch(path, @"\Aassets/missions/(?:wonder_crafting[0-3]|vesuvius[1-3]|place_glass_pyramid|hot_air_balloon_repair_patch0)_icon\.png\z") ||
        Regex.IsMatch(path, @"\Aassets/decorations/deco_alien_rescue_aliens/local_deco_alien_rescue_alien_(?:baby|dad|dog|mom)(?:_pre)?_(?:SW|SE)\.png\z") ||
        Regex.IsMatch(path, @"\Aassets/winterTree/deco_winter_trees/(?:deco_holly_tree_(?:ALL|104)|deco_snow_tree_[bc]_(?:SW|SE|104))\.png\z");

    public static Dictionary<string, string> Index(string root, ILogger logger)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var dir = Path.Combine(root, "local-art-v1");
        var manifest = Path.Combine(dir, "manifest.json");
        if (!File.Exists(manifest)) return result;
        try
        {
            if (new FileInfo(manifest).Length > 256000) return result;
            var entries = JsonSerializer.Deserialize<Sprite[]>(File.ReadAllText(manifest));
            if (entries is null || entries.Length > 512) return result;
            foreach (var entry in entries)
            {
                if (entry is not { source: "generated-local", path: not null, width: > 0 and <= 1024, height: > 0 and <= 1024 } ||
                    !ReviewedPath(entry.path)) continue;
                var file = Path.Combine(dir, entry.path[7..]);
                if (!File.Exists(file) || new FileInfo(file).Length > 4194304) continue;
                var bytes = File.ReadAllBytes(file);
                if (Convert.ToHexString(SHA256.HashData(bytes)) != entry.sha256) continue;
                if (MapLayer(entry.path) is { } layer &&
                    (entry.width != layer.Width || entry.height != layer.Height ||
                     !bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))) continue;
                if ((MissionArt(entry.path) != null || entry.path == TimeCapsuleLetter.Blank || entry.path == WaterfallPanel || QuestFeedCard(entry.path) || MarketCard(entry.path)) && !ValidCard(entry, bytes)) continue;
                using var bitmap = SkiaSharp.SKBitmap.Decode(bytes);
                if (bitmap is null || bitmap.Width != entry.width || bitmap.Height != entry.height) continue;
                result.TryAdd("/" + entry.path, file);
            }
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("Local sprite manifest unavailable ({Type})", ex.GetType().Name);
            result.Clear();
        }
        return result;
    }

    private const string RescueFolder = "assets/decorations/deco_alien_rescue_aliens/";

    // These are static pictures, never single-frame files masquerading as an animation sheet.
    internal static void RepairRescueArt(XDocument doc, HashSet<string> originals,
        IReadOnlyDictionary<string, string> local)
    {
        if (local.Count == 0) return;
        foreach (var item in doc.Descendants("items").Elements("item"))
        {
            var name = (string?)item.Attribute("name");
            if (name is null || !name.StartsWith("deco_alien_rescue_alien_", StringComparison.Ordinal)) continue;
            foreach (var group in item.Elements("image").Where(e => (string?)e.Attribute("name") == "static"))
            {
                var direction = (string?)group.Attribute("direction");
                if (direction is not ("SW" or "SE")) continue;
                var sprite = $"{RescueFolder}local_{name}_{direction}.png";
                if (!local.ContainsKey("/" + sprite)) continue;
                var layers = group.Elements("image").ToArray();
                if (layers.Length == 0 || layers.Any(layer =>
                {
                    var urls = layer.DescendantsAndSelf().Attributes("url").Select(a => a.Value).ToArray();
                    return urls.Length == 0 || urls.Any(url => !url.StartsWith(RescueFolder, StringComparison.Ordinal)
                        || originals.Contains(url));
                })) continue;
                layers.Remove();
                group.Add(new XElement("image", new XAttribute("url", sprite),
                    new XAttribute("offsetX", -10), new XAttribute("offsetY", -51)));
            }
        }
    }

    public static void FilterMissingEffects(XDocument doc, HashSet<string> originals)
    {
        foreach (var layer in doc.Descendants("image").Where(e =>
            (string?)e.Attribute("className") == "AnimatedBitmap").ToArray())
        {
            var files = layer.Elements("asset").Select(a => (string?)a.Attribute("url")).ToArray();
            if (files.Length != 1 || files[0] is not string path || originals.Contains(path)) continue;
            if (path.StartsWith("assets/keys/key_land_hillside/SW_key_hillside_anim", StringComparison.Ordinal) ||
                path.StartsWith("assets/broadway/bro_broadway01/", StringComparison.Ordinal) ||
                (Regex.IsMatch(path, @"\Aassets/businesses/bus_tall_casino/bus_tall_casino_(?:light|fountine_ball|fountine_water)_anim_(?:SW|SE)_[0-9]+_[0-9]+x[0-9]+\.png\z") &&
                 layer.Parent?.Elements("image").Any(e =>
                     (string?)e.Attribute("url") is "assets/businesses/bus_tall_casino/bus_tall_casino_SW.png"
                         or "assets/businesses/bus_tall_casino/bus_tall_casino_SE.png") == true &&
                 (originals.Contains("assets/businesses/bus_tall_casino/bus_tall_casino_SW.png") ||
                  originals.Contains("assets/businesses/bus_tall_casino/bus_tall_casino_SE.png"))))
                layer.Remove();
        }
    }
}
