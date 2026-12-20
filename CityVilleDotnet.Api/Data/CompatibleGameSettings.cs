using System.Buffers.Binary;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace CityVilleDotnet.Api.Data;

// Changes only visual metadata, never gameplay rules or the original archive.
public static class CompatibleGameSettings
{
    private static readonly Regex Dimensions = new(@"_(\d+)x(\d+)\.png$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Direction = new(@"(?<![A-Za-z0-9])(NE|NW|SE|SW|N|S|E|W)(?![A-Za-z0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static string Stem(string path) => Dimensions.Replace(Path.GetFileName(path), "");
    private static bool SameOrientationFamily(string a, string b) =>
        Direction.Matches(a).Count == 1 && Direction.Matches(b).Count == 1 &&
        string.Equals(Direction.Replace(a, "@"), Direction.Replace(b, "@"), StringComparison.OrdinalIgnoreCase);
    private static bool WholeNumber(string? value, out int result)
    {
        result = 0;
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ||
            !double.IsFinite(v) || v < 1 || v > int.MaxValue || v != Math.Truncate(v)) return false;
        result = (int)v;
        return true;
    }

    // The original level 2/3 dam render groups are incomplete in surviving packs.
    // Keep the entire lower-level render group together: offsets, dimensions and frame layout.
    // Never change the item, its mechanics, its upgrade, or its map footprint.
    private static void RepairDamVisuals(XDocument doc, HashSet<string> exact, ILogger logger)
    {
        bool Complete(XElement image) => image.DescendantsAndSelf().Attributes("url")
            .All(a => exact.Contains(a.Value));
        foreach (var container in doc.Descendants("item").Where(i => (string?)i.Attribute("name") == "mun_dam").Select(i => i.Parent).OfType<XElement>().Distinct())
        {
            var items = container.Elements("item").ToArray();
            var baseItem = items.FirstOrDefault(i => (string?)i.Attribute("name") == "mun_dam");
            var lower = baseItem?.Elements("image").FirstOrDefault(i => (string?)i.Attribute("name") == "static");
            if (lower is null || !Complete(lower)) continue;
            foreach (var level in new[] { "mun_dam_2", "mun_dam_3" })
            {
                var item = items.FirstOrDefault(i => (string?)i.Attribute("name") == level);
                var target = item?.Elements("image").FirstOrDefault(i => (string?)i.Attribute("name") == "static");
                if (target is null || Complete(target)) continue;
                // The historical completed dam is intact and visually closer to the top upgrade.
                // Its placement offsets are preserved by the original Halloween dam definition.
                var classic = "assets/powerstations/pow_dam/pow_dam_SW.png";
                var isNight = lower.DescendantsAndSelf().Attributes("url").Any(a => a.Value.Contains("/night/", StringComparison.OrdinalIgnoreCase));
                XElement replacement;
                if (level == "mun_dam_3" && !isNight && exact.Contains(classic))
                {
                    replacement = new XElement("image",
                        new XAttribute("name", "static"), new XAttribute("direction", "ALL"),
                        new XAttribute("width", 354), new XAttribute("height", 308),
                        new XElement("image", new XAttribute("type", "building"), new XAttribute("url", classic),
                            new XAttribute("hotX", 0), new XAttribute("hotY", 0),
                            new XAttribute("offsetX", 27), new XAttribute("offsetY", 55)));
                }
                else
                {
                    var level2 = items.FirstOrDefault(i => (string?)i.Attribute("name") == "mun_dam_2")?
                        .Elements("image").FirstOrDefault(i => (string?)i.Attribute("name") == "static");
                    replacement = new XElement(level == "mun_dam_3" && level2 is not null && Complete(level2) ? level2 : lower);
                }
                target.ReplaceWith(replacement);
                logger.LogInformation("Dam visual fallback for {Level}; gameplay unchanged", level);
            }
        }
    }

    // Optional visual substitutes derived from surviving art of the same item/collection.
    // Only replace entirely missing render groups. Retain object IDs, state, hotspots and gameplay.
    private static void RepairEqualityAndBullVisuals(XDocument doc, HashSet<string> exact, IReadOnlyDictionary<string, string> localArt, ILogger logger)
    {
        void ReplaceMissing(XElement item, string path, int width, int height, int offsetX, int offsetY, bool building)
        {
            if (!exact.Contains(path)) return;
            foreach (var group in item.Elements("image").Where(e => (string?)e.Attribute("name") == "static"))
            {
                var urls = group.DescendantsAndSelf().Attributes("url").ToArray();
                if (urls.Length == 0) continue;
                // A split residence needs both halves before the original layout can be used.
                const string district = "assets/districts/dst_equality/";
                if (urls.All(a => a.Value.StartsWith(district, StringComparison.Ordinal)))
                {
                    if (urls.All(a => exact.Contains(a.Value) || localArt.ContainsKey("/" + a.Value))) continue;
                }
                else if (urls.Any(a => exact.Contains(a.Value))) continue;
                group.Elements("image").Remove();
                group.Elements("asset").Remove();
                group.Attribute("url")?.Remove();
                group.SetAttributeValue("width", width);
                group.SetAttributeValue("height", height);
                var sprite = new XElement("image", new XAttribute("url", path),
                    new XAttribute("offsetX", offsetX), new XAttribute("offsetY", offsetY));
                if (building) sprite.SetAttributeValue("type", "building");
                group.Add(sprite);
                logger.LogInformation("Temporary static visual for {Item}: {Asset}", (string?)item.Attribute("name"), path);
            }
        }

        foreach (var item in doc.Descendants("items").Elements("item"))
        {
            switch ((string?)item.Attribute("name"))
            {
                // This is the complete 12x12 macro BEFORE it explodes into its separate parts.
                // Never use the full district as a 4x4 base or as each of its buildings.
                case "macro_equality":
                    ReplaceMissing(item, "assets/districts/dst_equality/dst_equality_SW.png", 424, 422, -3, 4, true);
                    break;
                // Both donor residences are original 4x4 buildings of the same collection.
                // These are approximations, not recovered original district-level render groups.
                case "community_level1_district_equality":
                    ReplaceMissing(item, "assets/residences/res_equality_building04/res_equality_building04_SW.png", 202, 232, -1, 3, true);
                    break;
                case "community_level2_district_equality":
                case "community_level3_district_equality":
                    ReplaceMissing(item, "assets/residences/res_equality_building02/res_equality_building02_SW.png", 185, 314, -1, -1, true);
                    break;
                // Same bull, original icon, static and low resolution, no invented atlas/texture.
                case "city_center_1_district_equality":
                case "city_center_2_district_equality":
                case "city_center_3_district_equality":
                    ReplaceMissing(item, "assets/residences/res_equality_building02/res_equality_building02_SW.png", 185, 314, -1, -1, true);
                    break;
                case "mall_level1_district_equality":
                case "mall_level2_district_equality":
                case "mall_level3_district_equality":
                    ReplaceMissing(item, "assets/residences/res_equality_building04/res_equality_building04_SW.png", 202, 232, -1, 3, true);
                    break;
                case "deco_macro_district_equality_base":
                    // The original layer spans the entire 12x12 macro, not the 4x4 logical anchor.
                    // Keep its original group geometry and offset; use an existing 12x12 ground tile.
                    foreach (var group in item.Elements("image").Where(e => (string?)e.Attribute("name") == "static"))
                    {
                        const string ground = "assets/bases/base_tanconcrete/base_tanconcrete_12x12.png";
                        var layer = group.Elements("image").FirstOrDefault();
                        if (layer?.Attribute("url") is { } url && exact.Contains(ground) &&
                            !exact.Contains(url.Value) && !localArt.ContainsKey("/" + url.Value))
                            layer.SetAttributeValue("url", ground);
                    }
                    break;
                case "deco_buckingbull":
                    ReplaceMissing(item, "assets/decorations/deco_buckingbull/deco_buckingbull01_icon.png", 75, 75, 0, 0, false);
                    break;
            }
        }
    }

    // Preserve real artwork whenever present. Substitute only a known original of the same
    // building family, and preserve the server's item definitions and construction requirements.
    private static void RepairFactoryParkAndBalloons(XDocument doc, HashSet<string> exact, IReadOnlyDictionary<string, string> localArt, ILogger logger)
    {
        foreach (var container in doc.Descendants("items"))
        {
            var items = container.Elements("item").Where(i => i.Attribute("name") is not null)
                .GroupBy(i => (string)i.Attribute("name")!).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            XElement? Find(string name) => items.GetValueOrDefault(name);
            bool Exists(string? path) => path is not null && exact.Contains(path);
            var factory = "assets/factories/bus_glass_factory/bus_glass_factory_stage_3_sw.png";
            if (Exists(factory))
            {
                foreach (var item in items.Values.Where(i => Regex.IsMatch((string)i.Attribute("name")!, @"^(glass_factory_wing_[1-4](_construction)?|macro_glass_factory)$")))
                {
                    foreach (var layer in item.Elements("image").SelectMany(i => i.DescendantsAndSelf("image")))
                    {
                        var url = (string?)layer.Attribute("url");
                        if (url is null || Exists(url) || !Regex.IsMatch(url, @"^assets/factories/bus_glass_factory/bus_glass_factory_stage_[124]_SW\.png$", RegexOptions.IgnoreCase)) continue;
                        // Wing 3 is a surviving 236x132 factory component. Retain each wing's
                        // original attachment point, especially the macro's four separate layers.
                        layer.SetAttributeValue("url", factory);
                        logger.LogInformation("Glass factory visual substitute: {Missing}", url);
                    }
                }
            }

            var park = Find("mun_national_park_hq_1");
            var parkDonor = park?.Elements("image").FirstOrDefault(i => (string?)i.Attribute("name") == "static" &&
                i.DescendantsAndSelf().Attributes("url").Any() && i.DescendantsAndSelf().Attributes("url").All(a => Exists(a.Value)));
            if (parkDonor is not null)
            {
                foreach (var item in items.Values.Where(i => Regex.IsMatch((string)i.Attribute("name")!, @"^mun_national_park_hq_[1-4]$")))
                {
                    foreach (var group in item.Elements("image").Where(i => (string?)i.Attribute("name") == "static").ToArray())
                    {
                        var building = group.Elements("image").FirstOrDefault(i => (string?)i.Attribute("type") == "building");
                        if (building is null || Exists((string?)building.Attribute("url"))) continue;
                        var donor = park!.Elements("image").FirstOrDefault(i => (string?)i.Attribute("name") == "static" &&
                            (string?)i.Attribute("direction") == (string?)group.Attribute("direction") &&
                            i.DescendantsAndSelf().Attributes("url").Any() && i.DescendantsAndSelf().Attributes("url").All(a => Exists(a.Value))) ?? parkDonor;
                        var replacement = new XElement(donor);
                        replacement.SetAttributeValue("direction", (string?)group.Attribute("direction"));
                        group.ReplaceWith(replacement);
                    }
                }
            }

            foreach (var family in new[] { "labrador", "panda", "pink_unicorn", "t_rex" })
            {
                var prefix = "partnerbuild_" + family + "_balloon";
                var completed = Find(prefix + "_7");
                if (completed is null) continue;
                var donorGroups = completed.Elements("image").Where(i => (string?)i.Attribute("name") == "static")
                    .Select(i => (Group: i, Sprite: i.Elements("image").FirstOrDefault(x => (string?)x.Attribute("type") == "building" && Exists((string?)x.Attribute("url")))))
                    .Where(x => x.Sprite is not null).ToArray();
                if (donorGroups.Length == 0) continue;
                for (var stage = 1; stage <= 7; stage++)
                {
                    var item = Find(stage == 1 ? prefix : prefix + "_" + stage);
                    if (item is null) continue;
                    // Experimental client-only adjustment for unfinished balloons with substitute art.
                    // Keep all original gate, price, footprint and progression data.
                    var pickOffset = item.Element("pickOffset");
                    var replacedMapSprite = item.Elements("image").Where(i => (string?)i.Attribute("name") == "static")
                        .SelectMany(i => i.Elements("image").Where(e => (string?)e.Attribute("type") == "building"))
                        .Any(e => !Exists((string?)e.Attribute("url")));
                    if (stage < 7 && replacedMapSprite && (string?)pickOffset?.Attribute("y") == "275")
                    {
                        pickOffset!.SetAttributeValue("y", 0);
                        logger.LogInformation("Experimental picking offset reset for {Item}", (string?)item.Attribute("name"));
                    }
                    foreach (var group in item.Elements("image").Where(i => (string?)i.Attribute("name") is "static" or "present" or "partnerBuildDialogIcon").ToArray())
                    {
                        var sprite = group.Elements("image").FirstOrDefault(i => (string?)i.Attribute("type") == "building");
                        if (sprite is null) continue;
                        var requested = (string?)sprite.Attribute("url");
                        // Keep authored offsets when the exact stage is available locally.
                        var available = requested != null &&
                            ((family == "panda" && requested.StartsWith("assets/roadattractions/", StringComparison.Ordinal) &&
                              localArt.ContainsKey("/" + requested)) ||
                             Middleware.FallbackAssetMiddleware.HasBalloonPreview(requested, exact));
                        if (!Exists(requested) && !available)
                        {
                            var donor = donorGroups.FirstOrDefault(x => (string?)x.Group.Attribute("direction") == (string?)group.Attribute("direction"));
                            if (donor.Sprite is null) donor = donorGroups[0];
                            var replacement = new XElement(donor.Sprite!);
                            // Dialog images have their own positioning; do not reuse map offsets there.
                            if ((string?)group.Attribute("name") == "partnerBuildDialogIcon")
                            {
                                replacement.SetAttributeValue("offsetX", (string?)sprite.Attribute("offsetX"));
                                replacement.SetAttributeValue("offsetY", (string?)sprite.Attribute("offsetY"));
                            }
                            else
                            {
                                group.SetAttributeValue("width", (string?)donor.Group.Attribute("width"));
                                group.SetAttributeValue("height", (string?)donor.Group.Attribute("height"));
                            }
                            sprite.ReplaceWith(replacement);
                        }
                        // Missing scaffolding/shadow overlays used to render construction placeholders
                        // on top of the balloon. Do not remove any overlay that actually survives.
                        foreach (var layer in group.Elements("image").Where(i => (string?)i.Attribute("type") != "building").ToArray())
                        {
                            var url = (string?)layer.Attribute("url");
                            if (url is not null && !Exists(url) && (url.StartsWith("assets/roadattractions/scaffolding/", StringComparison.OrdinalIgnoreCase) ||
                                url.Equals("assets/decorations/shadow_large.png", StringComparison.OrdinalIgnoreCase)))
                                layer.Remove();
                        }
                    }
                }
            }
        }
    }


    // Explicit same-object icon substitutes, only for wholly missing render groups.
    // These are low-resolution static approximations, not recovered animations.
    private static void RepairOtherBalloons(XDocument doc, HashSet<string> exact)
    {
        var allowed = new HashSet<string>(StringComparer.Ordinal)
        {
            "deco_hotairballoon", "npc_hotairballoon", "deco_mjballoon",
            "deco_hotair_balloon_repairshop", "bus_hotairballoon_repairshop",
            "mun_supermuni_weather_balloon"
        };
        foreach (var item in doc.Descendants("items").Elements("item").Where(i => allowed.Contains((string?)i.Attribute("name") ?? "")))
        {
            var icon = item.Elements("image").FirstOrDefault(i => (string?)i.Attribute("name") == "icon");
            var path = (string?)icon?.Attribute("url");
            if (path is null || !exact.Contains(path)) continue;
            foreach (var group in item.Elements("image").Where(i => (string?)i.Attribute("name") == "static").ToArray())
            {
                var urls = group.DescendantsAndSelf().Attributes("url").ToArray();
                if (urls.Length == 0 || urls.Any(a => exact.Contains(a.Value))) continue;
                group.Elements("image").Remove();
                group.Elements("asset").Remove();
                group.Attribute("url")?.Remove();
                group.Attribute("className")?.Remove();
                group.Add(new XElement("image", new XAttribute("type", "building"),
                    new XAttribute("url", path), new XAttribute("offsetX", 0), new XAttribute("offsetY", 0)));
            }
        }
    }

    // Only visual recovery for the electric company. The final original SW sprite survives;
    // do not use it as an animation atlas or alter construction, costs or production.
    private static void RepairElectricCompany(XDocument doc, HashSet<string> exact)
    {
        const string donor = "assets/municipals/mun_powerstation/dtwn_mun_powerstation03_sw.png";
        const string folder = "assets/municipals/mun_powerstation/";
        if (!exact.Contains(donor)) return;
        foreach (var item in doc.Descendants("items").Elements("item").Where(i =>
                     (string?)i.Attribute("name") is "mun_electricco" or "mun_electricco_2" or "mun_electricco_3" or "mun_electricco_4"))
        {
            foreach (var group in item.Elements("image").Where(i => (string?)i.Attribute("name") == "static"))
            {
                var primary = group.Elements("image").FirstOrDefault(i =>
                    ((string?)i.Attribute("url"))?.StartsWith(folder, StringComparison.OrdinalIgnoreCase) == true);
                if (primary is null) continue;
                if (!exact.Contains((string)primary.Attribute("url")!))
                {
                    primary.SetAttributeValue("url", donor);
                    primary.SetAttributeValue("offsetX", 0);
                    primary.SetAttributeValue("offsetY", 1);
                    group.SetAttributeValue("width", 306);
                    group.SetAttributeValue("height", 226);
                }
                // Omit only wholly absent effect layers of this building, never a surviving atlas.
                foreach (var layer in group.Elements("image").Where(i => (string?)i.Attribute("className") == "AnimatedBitmap").ToArray())
                {
                    var urls = layer.DescendantsAndSelf().Attributes("url").Select(x => x.Value).ToArray();
                    if (urls.Length > 0 && urls.All(u => u.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && !exact.Contains(u)))
                        layer.Remove();
                }
            }
        }
    }

    // Reuse the complete geometry of a surviving simple render group of the same item.
    // Never infer an animation, a composite layer or a different building.
    private static void RepairSimpleStaticOrientations(XDocument doc, HashSet<string> exact, ILogger logger)
    {
        static bool Simple(XElement group)
        {
            if ((string?)group.Attribute("name") != "static" ||
                (string?)group.Attribute("direction") is not ("SW" or "SE" or "NW" or "NE") ||
                group.Attributes().Any(a => a.Name.LocalName is not ("name" or "direction" or "width" or "height")))
                return false;
            var layers = group.Elements().ToArray();
            return layers.Length == 1 && layers[0].Name == "image" &&
                (string?)layers[0].Attribute("type") == "building" && !layers[0].HasElements &&
                layers[0].Attributes().All(a => a.Name.LocalName is "type" or "url" or "offsetX" or "offsetY" or "hotX" or "hotY") &&
                (string?)layers[0].Attribute("url") is { } url &&
                url.StartsWith("assets/", StringComparison.Ordinal) &&
                url.EndsWith(".png", StringComparison.OrdinalIgnoreCase) &&
                !url.Split('/').Any(p => p is "." or ".." || p.Contains('\\') || p.Contains(':'));
        }

        static string Url(XElement group) => (string)group.Element("image")!.Attribute("url")!;

        foreach (var item in doc.Descendants("items").Elements("item"))
        {
            var groups = item.Elements("image").Where(Simple).ToArray();
            var donors = groups.Where(g => exact.Contains(Url(g))).ToArray();
            foreach (var target in groups.Where(g => !exact.Contains(Url(g))))
            {
                var direction = (string)target.Attribute("direction")!;
                var donor = donors.FirstOrDefault(g =>
                    (string?)g.Attribute("direction") != direction &&
                    string.Equals(Path.GetDirectoryName(Url(g)), Path.GetDirectoryName(Url(target)), StringComparison.OrdinalIgnoreCase));
                if (donor is null) continue;
                var replacement = new XElement(donor);
                replacement.SetAttributeValue("direction", direction);
                logger.LogInformation("Static orientation substitute for {Item}: {Missing} -> {Donor}",
                    (string?)item.Attribute("name"), Url(target), Url(donor));
                target.ReplaceWith(replacement);
            }
        }
    }

    // The archive is mounted separately and may change between enumeration and reading.
    // A bad optional donor must not prevent the compatible XML from being generated.
    // Align all layers with the surviving ticket booth. A raw alternate-angle
    // response alone cannot compensate for a different anchor or frame height.
    private static void RepairTicketBooth(XDocument doc, HashSet<string> exact, string root, ILogger logger)
    {
        const string folder = "assets/municipals/mun_ticketbooth/";
        const string prefix = folder + "mun_booth_level3_";
        const string strip = prefix + "lights_SW.png";
        bool DimensionsMatch(string path, int w, int h) => exact.Contains(path) &&
            TryReadAtlasDimensions(Path.Combine(root, path), logger, out var width, out var height) &&
            width == w && height == h;
        static string? Source(XElement layer) => (string?)layer.Attribute("url") ??
            (layer.Elements("asset").Count() == 1 ? (string?)layer.Element("asset")!.Attribute("url") : null);
        static bool Matches(XElement layer, int n, int w, int h) =>
            (string?)layer.Attribute("className") == "AnimatedBitmap" &&
            (string?)layer.Attribute("numFrames") == n.ToString(CultureInfo.InvariantCulture) &&
            double.TryParse((string?)layer.Attribute("frameWidth"), CultureInfo.InvariantCulture, out var width) && width == w &&
            double.TryParse((string?)layer.Attribute("frameHeight"), CultureInfo.InvariantCulture, out var height) && height == h;

        foreach (var item in doc.Descendants("item").Where(i => (string?)i.Attribute("name") == "mun_carnivalticketbooth_3"))
        {
            var groups = item.Elements("image").Where(g => (string?)g.Attribute("name") == "static").ToArray();
            if (!exact.Contains(prefix + "lights_SW_80x36.png") && DimensionsMatch(strip, 160, 35))
            {
                foreach (var group in groups.Where(g => (string?)g.Attribute("direction") is "SW" or "NE"))
                foreach (var layer in group.Elements("image").Where(i =>
                    i.Element("asset") != null && Source(i) == prefix + "lights_SW_80x36.png" && Matches(i, 2, 80, 36)))
                {
                    layer.Element("asset")!.SetAttributeValue("url", strip);
                    layer.SetAttributeValue("frameHeight", 35);
                }
            }

            var sw = groups.FirstOrDefault(g => (string?)g.Attribute("direction") == "SW");
            if (sw is null || !DimensionsMatch(prefix + "SW.png", 111, 78)) continue;
            var layers = sw.Elements().ToArray();
            if (layers.Length != 4 || Source(layers[0]) != prefix + "SW.png" ||
                Source(layers[1]) != prefix + "SW_Anim.png" || !Matches(layers[1], 12, 52, 32) ||
                !DimensionsMatch(prefix + "SW_Anim.png", 208, 96) ||
                Source(layers[2]) != strip || !Matches(layers[2], 2, 80, 35) || !DimensionsMatch(strip, 160, 35) ||
                Source(layers[3]) != folder + "clown_teaser_anim_45x101.png" || !Matches(layers[3], 24, 45, 101) ||
                !DimensionsMatch(folder + "clown_teaser_anim_45x101.png", 225, 505)) continue;

            foreach (var target in groups.Where(g => (string?)g.Attribute("direction") is "SE" or "NW"))
            {
                var old = target.Elements().Select(Source).ToArray();
                if (old.Length != 4 || old[0] != prefix + "SE.png" || old[1] != prefix + "SE_Anim_52x34.png" ||
                    old[2] != prefix + "lights_SE.png" || old[3] != Source(layers[3]) ||
                    old.Take(3).Any(path => exact.Contains(path!))) continue;
                var copy = new XElement(sw);
                copy.SetAttributeValue("direction", (string?)target.Attribute("direction"));
                target.ReplaceWith(copy);
            }
        }
    }

    private static bool TryReadAtlasDimensions(string file, ILogger logger, out int width, out int height)
    {
        width = height = 0;
        try
        {
            using var stream = File.OpenRead(file);
            Span<byte> header = stackalloc byte[33];
            stream.ReadExactly(header);
            if (!header[..8].SequenceEqual(new byte[] { 137,80,78,71,13,10,26,10 }) ||
                BinaryPrimitives.ReadUInt32BigEndian(header[8..12]) != 13 ||
                !header[12..16].SequenceEqual("IHDR"u8))
                return false;
            width = BinaryPrimitives.ReadInt32BigEndian(header[16..20]);
            height = BinaryPrimitives.ReadInt32BigEndian(header[20..24]);
            return width > 0 && height > 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Skipping unreadable optional atlas {File}", file);
            return false;
        }
    }

    // Verified original fox atlas: 306x288, cells 51x48, 36 slots for 35 frames.
    // Preserve the original shader texture and all animation settings except frame width.
    private static void RepairFoxShader(XDocument doc, HashSet<string> exact, string root, ILogger logger)
    {
        const string folder = "assets/zoo/animals_mountain/animal_fox/";
        const string donor = folder + "animal_fox_SE_pb_51x48.png";
        const string texture = folder + "animal_fox_tex_01.png";
        if (!exact.Contains(donor) || !exact.Contains(texture) ||
            !TryReadAtlasDimensions(Path.Combine(root, donor), logger, out var w, out var h) ||
            w % 51 != 0 || h % 48 != 0 || (long)(w / 51) * (h / 48) < 35) return;
        foreach (var item in doc.Descendants("items").Elements("item").Where(i =>
            (string?)i.Attribute("name") is "animal_fox" or "animal_natlpark_fox"))
        {
            foreach (var image in item.Elements("image").Where(g => (string?)g.Attribute("name") == "static").Elements("image"))
            {
                if ((string?)image.Attribute("className") != "AnimatedShaderBitmap" ||
                    !WholeNumber((string?)image.Attribute("numFrames"), out var frames) || frames != 35 ||
                    !WholeNumber((string?)image.Attribute("frameHeight"), out var height) || height != 48 ||
                    image.Elements("asset").Count() != 2) continue;
                var animation = image.Elements("asset").SingleOrDefault(a => (string?)a.Attribute("name") == "animation");
                var shader = image.Elements("asset").SingleOrDefault(a => (string?)a.Attribute("name") == "texture");
                var requested = (string?)animation?.Attribute("url");
                if (requested is null || exact.Contains(requested) ||
                    (requested != folder + "animal_fox_SE_pb_52x48.png" &&
                     requested != folder + "animal_fox_SW_pb_50x48.png") ||
                    (string?)shader?.Attribute("url") != texture) continue;
                animation!.SetAttributeValue("url", donor);
                image.SetAttributeValue("frameWidth", 51);
                logger.LogInformation("Fox shader atlas repaired: {Asset}", requested);
            }
        }
    }

    // Collection token names correspond to their source object in the original XML.
    // Only visual icon/initial groups are changed, never collection rewards or mechanics.
    private static void RepairCollectionIcons(XDocument doc, HashSet<string> exact, ILogger logger)
    {
        var names = doc.Descendants("collections").Elements("collection").Elements("collectables")
            .Elements("collectable").Select(c => (string?)c.Attribute("name")).OfType<string>()
            .ToHashSet(StringComparer.Ordinal);
        static bool IsIcon(XElement e) => (string?)e.Attribute("name") is "icon" or "initial";
        bool Available(string? p) => p is not null && p.StartsWith("assets/", StringComparison.Ordinal) &&
            p.EndsWith(".png", StringComparison.OrdinalIgnoreCase) &&
            !p.Split('/').Any(s => s is "." or ".." || s.Contains('\\') || s.Contains(':')) && exact.Contains(p);
        foreach (var container in doc.Descendants("items"))
        {
            var items = container.Elements("item").Where(i => i.Attribute("name") is not null)
                .GroupBy(i => (string)i.Attribute("name")!).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            foreach (var name in names)
            {
                if (!items.TryGetValue(name, out var item)) continue;
                var icons = item.Elements("image").Where(IsIcon).ToArray();
                var donor = icons.Select(g => (string?)g.Attribute("url")).FirstOrDefault(Available);
                if (donor is null && icons.Length == 0 && name.EndsWith("_token", StringComparison.Ordinal) &&
                    items.TryGetValue(name[..^6], out var source))
                {
                    donor = source.Elements("image").Where(g => (string?)g.Attribute("name") == "icon")
                        .Select(g => (string?)g.Attribute("url")).FirstOrDefault(Available);
                    if (donor is not null)
                    {
                        item.Add(new XElement("image", new XAttribute("name", "icon"), new XAttribute("url", donor)));
                        item.Add(new XElement("image", new XAttribute("name", "initial"), new XAttribute("url", donor)));
                        logger.LogInformation("Collection token icon recovered: {Item}", name);
                    }
                    continue;
                }
                if (donor is null) continue;
                foreach (var group in icons.Where(g => !g.HasElements && g.Attribute("url") is not null &&
                    !Available((string?)g.Attribute("url"))))
                    group.SetAttributeValue("url", donor);
            }
        }
    }

    // Both completed mothership composites survive in the original 2012 archive.
    // This is a static visual substitute, not restoration of the lost construction/lighting animations.
    private static void RepairAlienShipVisuals(XDocument doc, HashSet<string> exact, string root, ILogger logger)
    {
        const string folder = "assets/decorations/deco_alien_rescue_ship/";
        foreach (var item in doc.Descendants("items").Elements("item").Where(i =>
            Regex.IsMatch((string?)i.Attribute("name") ?? "", @"^deco_alien_rescue_ship_[1-8]$")))
        {
            foreach (var group in item.Elements("image").Where(g => (string?)g.Attribute("name") == "static"))
            {
                var direction = (string?)group.Attribute("direction");
                if (direction is not ("SW" or "SE")) continue;
                var urls = group.DescendantsAndSelf().Attributes("url").Select(a => a.Value).ToArray();
                // Never remove surviving layers, or a resource from outside this known family.
                if (urls.Length == 0 || urls.Any(u => !u.StartsWith(folder, StringComparison.Ordinal) || exact.Contains(u)))
                    continue;
                var donor = folder + "mun_ufo_mothership_lv2_" + direction + ".png";
                if (!exact.Contains(donor) ||
                    !TryReadAtlasDimensions(Path.Combine(root, donor), logger, out var width, out var height) ||
                    width != (direction == "SW" ? 208 : 204) || height != 185) continue;

                // Anchor from the same orientation's original final-stage shadow layer.
                // Composite alignment remains subject to in-client visual verification.
                group.Elements("image").Remove();
                group.Elements("asset").Remove();
                group.SetAttributeValue("width", width);
                group.SetAttributeValue("height", height);
                group.Add(new XElement("image", new XAttribute("url", donor),
                    new XAttribute("offsetX", direction == "SW" ? -30 : -21),
                    new XAttribute("offsetY", -9)));
                logger.LogInformation("Static mothership substitute for {Item} {Direction}",
                    (string?)item.Attribute("name"), direction);
            }
        }
    }

    // Villa Igualdad is hood_agnostic, not the district macro. Only its 75px icon survives.
    // Reuse a complete lower static state, never replace individual missing tiles independently.
    private static void RepairAgnosticHoodAndWaterTower(XDocument doc, HashSet<string> exact, string root, ILogger logger)
    {
        const string hood = "assets/neighborhoods/neig_neighborhood16/neig_neighborhood16_";
        const string water = "assets/skyscrapers/sky_water_skyscraper/sky_water_skyscraper_";
        bool HasIcon(string path) => exact.Contains(path) &&
            TryReadAtlasDimensions(Path.Combine(root, path), logger, out var w, out var h) && w == 75 && h == 75;
        foreach (var item in doc.Descendants("items").Elements("item"))
        {
            var name = (string?)item.Attribute("name");
            if (name is "hood_agnostic_level1" or "hood_agnostic_level2" or "hood_agnostic_level3")
            {
                var groups = item.Elements("image").Where(g => (string?)g.Attribute("name") is "static" or "house1" or "house2" or "house3").ToArray();
                foreach (var group in groups)
                {
                    var direction = (string?)group.Attribute("direction");
                    if (direction is not ("SW" or "SE" or "NW" or "NE")) continue;
                    var urls = group.DescendantsAndSelf().Attributes("url").Select(a => a.Value).ToArray();
                    if (urls.Length == 0 || urls.Any(u => !u.StartsWith(hood, StringComparison.Ordinal) || exact.Contains(u))) continue;
                    // Original level-one art is shared by SW/NE and SE/NW.
                    var angle = direction is "SW" or "NE" ? "SW" : "SE";
                    var path = hood + "lv1_" + angle + ".png";
                    var alternate = hood + "lv1_" + (angle == "SW" ? "SE" : "SW") + ".png";
                    if (!exact.Contains(path) && exact.Contains(alternate)) path = alternate;
                    var generated = !exact.Contains(path);
                    if (generated && !HasIcon(hood + "icon.png")) continue;
                    group.Elements("image").Remove();
                    group.Elements("asset").Remove();
                    if (generated)
                    {
                        group.SetAttributeValue("width", 320);
                        group.SetAttributeValue("height", 394);
                    }
                    else if (TryReadAtlasDimensions(Path.Combine(root, path), logger, out var w, out var h))
                    {
                        group.SetAttributeValue("width", w);
                        group.SetAttributeValue("height", h);
                    }
                    group.Add(new XElement("image", new XAttribute("type", "building"), new XAttribute("url", path),
                        new XAttribute("offsetX", 0), new XAttribute("offsetY", path.EndsWith("_SE.png", StringComparison.Ordinal) ? 1 : 0)));
                    logger.LogInformation("Villa Igualdad static substitute {Item} {State} {Direction}", name, (string?)group.Attribute("name"), direction);
                }
            }
            if (name != "skyscraper_water_6") continue;
            // A missing optional animation must not obscure a valid static original or reconstructed sprite.
            if (!exact.Contains(water + "lv6_SW.png") && !HasIcon(water + "lv6_icon.png")) continue;
            foreach (var group in item.Elements("image").Where(g => (string?)g.Attribute("name") is "planted" or "grown"))
            {
                foreach (var layer in group.Elements("image").Where(i => (string?)i.Attribute("className") == "AnimatedBitmap").ToArray())
                {
                    var urls = layer.DescendantsAndSelf().Attributes("url").Select(a => a.Value).ToArray();
                    if (urls.Length == 1 && urls[0] == water + "lv6_anim_SW_7_42x198.png" && !exact.Contains(urls[0]))
                        layer.Remove();
                }
            }
        }
    }


    // Omit only known missing optional overlays after ordinary atlas recovery.
    // Keep original stadium artwork, geometry, flags, mechanics and other items.
    private static void RepairEuroStadiumOverlays(XDocument doc, HashSet<string> exact, ILogger logger)
    {
        const string folder = "assets/stadiums/euro_stadium/mun_euro_stadium/";
        foreach (var item in doc.Descendants("items").Elements("item").Where(i => (string?)i.Attribute("name") == "euro_stadium"))
        foreach (var group in item.Elements("image").Where(i => (string?)i.Attribute("name") == "static"))
        {
            var direction = (string?)group.Attribute("direction");
            if (direction is not ("SW" or "SE")) continue;
            var basePath = folder + "mun_euro_stadium_" + direction + ".png";
            if (!exact.Contains(basePath) || !group.Elements("image").Any(i =>
                    i.Attribute("className") is null && string.Equals((string?)i.Attribute("url"), basePath, StringComparison.OrdinalIgnoreCase)))
                continue;
            foreach (var layer in group.Elements("image").Where(i => (string?)i.Attribute("className") == "AnimatedBitmap").ToArray())
            {
                var urls = layer.DescendantsAndSelf().Attributes("url").Select(a => a.Value).ToArray();
                if (urls.Length != 1 || exact.Contains(urls[0]) ||
                    !urls[0].StartsWith(folder, StringComparison.OrdinalIgnoreCase)) continue;
                var name = urls[0][folder.Length..];
                if (!Regex.IsMatch(name,
                    @"^(?:TV_anim_(?:SW|SE)_50_40x48|player_anim_(?:SW|SE)_60_110x64|mun_euro_stadium_crowd_(?:SW|SE)_1_238x82|FX_light_(?:top|flash|spot)_0[1-6]_(?:SW|SE)_12_\d+x\d+)\.png$",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) continue;
                layer.Remove();
                logger.LogInformation("European stadium: omitted missing optional visual layer {Asset}", urls[0]);
            }
        }
    }


    // The Downtown glass dance club has surviving base artwork, but the original
    // animation atlas references can be absent. Restrict this to its two known IDs.
    private static void RepairGlassDanceClubOverlays(XDocument doc, HashSet<string> exact, ILogger logger)
    {
        const string folder = "assets/downtown/businesses/bus_glass_dance_club/";
        foreach (var item in doc.Descendants("items").Elements("item").Where(i =>
                     (string?)i.Attribute("name") is "bus_glass_dance_club" or "bus_glass_dance_club_2"))
        foreach (var group in item.Elements("image").Where(i => (string?)i.Attribute("name") == "static"))
        {
            var direction = (string?)group.Attribute("direction");
            if (direction is not ("SW" or "SE")) continue;
            var basePath = folder + "bus_glass_dance_club_" + direction + ".png";
            if (!exact.Contains(basePath) || !group.Elements("image").Any(i =>
                    i.Attribute("className") is null && string.Equals((string?)i.Attribute("url"), basePath, StringComparison.OrdinalIgnoreCase)))
                continue;
            foreach (var layer in group.Elements("image").Where(i => (string?)i.Attribute("className") == "AnimatedBitmap").ToArray())
            {
                var urls = layer.DescendantsAndSelf().Attributes("url").Select(a => a.Value).ToArray();
                if (urls.Length != 1 || exact.Contains(urls[0]) ||
                    !urls[0].StartsWith(folder, StringComparison.OrdinalIgnoreCase)) continue;
                var name = urls[0][folder.Length..];
                // The misspelling "galss" belongs to the original XML.
                if (!Regex.IsMatch(name,
                    @"^(?:bus_galss_dance_club_anim_light_0[1-4]_(?:SW|SE)_16_\d+x\d+|bus_glass_dance_club_anim_grid_0[1-8]_(?:SW|SE)_60_\d+x\d+|bus_dance_club_DJ_anim_(?:SW|SE)_60_34x56|bus_dance_club_crowd_dance_anim_(?:SW|SE)_60_54x72|corp_bus_dance_club_dance_02_anim_(?:SW|SE)_60_22x48)\.png$",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) continue;
                layer.Remove();
                logger.LogInformation("Glass dance club: omitted missing optional visual layer {Asset}", urls[0]);
            }
        }
    }


    // The original archive contains the final Area 51 base and the cosmopolitan
    // reception base, but not these explicitly identified animation atlases.
    // Never suppress an entire missing building or an unrelated animation.
    private static void RepairArea51AndWeddingOverlays(XDocument doc, HashSet<string> exact, ILogger logger)
    {
        const string area = "assets/area51/mun_area51/";
        const string wedding = "assets/municipals/mun_wedding_cosmo/";
        const string restaurant = "assets/businesses/bus_wedding_rehersal_restaurant_cosmo/";
        const string traditional = "assets/businesses/bus_wedding_rehersal_restaurant_traditional/";
        var areaNames = new[] { "mun_area51_lv6_51_number_{0}_2_12x20.png", "mun_area51_lv6_redlight_{0}_5_28x188.png",
            "mun_area51_lv6_blue_light_01_{0}_4_14x84.png", "mun_area51_lv6_blue_light_02_{0}_4_34x120.png",
            "mun_area51_lv6_blue_light_03_{0}_4_22x106.png", "mun_area51_lv6_top_light01_{0}_3_14x16.png",
            "Alien_{0}_24_22x32.png", "scientist_{0}_24_26x34.png", "buttom_light_{0}_8_22x32.png" };
        var weddingNames = new[] { restaurant + "eating_02_anim_{0}_40_34x38.png", restaurant + "waiter_anim_{0}_24_26x24.png",
            traditional + "oldfashion_eating_01_{0}_30_36x40.png", traditional + "oldfashion_eating_02_anim_{0}_40_36x38.png",
            wedding + "mun_wedding_cosmopolitan_top_{0}_anim_1_38_20.png", wedding + "guitar_paly_anim_{0}_37_26x34.png",
            restaurant + "FX_Light_01_{0}_2_16x16.png", restaurant + "FX_Light_02_{0}_2_16x16.png" };
        var angles = new[] { "SW", "SE" };
        var areaPaths = angles.SelectMany(a => areaNames.Select(n => area + string.Format(CultureInfo.InvariantCulture, n, a))).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var weddingPaths = angles.SelectMany(a => weddingNames.Select(n => string.Format(CultureInfo.InvariantCulture, n, a))).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var item in doc.Descendants("items").Elements("item"))
        {
            var name = (string?)item.Attribute("name");
            if (name is not ("mun_area51_5" or "mun_wedding_reception_cosmo_2")) continue;
            var isArea = name == "mun_area51_5";
            var allowed = isArea ? areaPaths : weddingPaths;
            foreach (var group in item.Elements("image").Where(i => (string?)i.Attribute("name") == "static"))
            {
                var direction = (string?)group.Attribute("direction");
                if (direction is not ("SW" or "SE")) continue;
                var basePath = (isArea ? area + "mun_area51_lv6_" : wedding + "mun_wedding_cosmopolitan_") + direction + ".png";
                if (!exact.Contains(basePath) || !group.Elements("image").Any(i =>
                        i.Attribute("className") is null && string.Equals((string?)i.Attribute("url"), basePath, StringComparison.OrdinalIgnoreCase)))
                    continue;
                foreach (var layer in group.Elements("image").Where(i => (string?)i.Attribute("className") == "AnimatedBitmap").ToArray())
                {
                    var urls = layer.DescendantsAndSelf().Attributes("url").Select(a => a.Value).ToArray();
                    if (urls.Length != 1 || exact.Contains(urls[0]) || !allowed.Contains(urls[0])) continue;
                    layer.Remove();
                    logger.LogInformation("Omitted missing optional overlay for {Item}: {Asset}", name, urls[0]);
                }
            }
        }
    }

    // Both halves of the original upgraded bridge art are absent from the archive.
    // Use a matched lower-level visual pair, never mix one recovered upgraded rail
    // with a differently sized standard rail, and leave gameplay metadata untouched.
    private static void RepairBridgeVisualPairs(XDocument doc, HashSet<string> exact, ILogger logger)
    {
        foreach (var items in doc.Descendants("items"))
        {
            var night = items.Parent?.Name.LocalName == "theme";
            if (!night && items.Parent != doc.Root) continue;
            var folder = night ? "assets/environment/night/roads/bridge/" : "assets/road/bridge/";
            XElement? Group(string name, string angle) =>
                items.Elements("item").SingleOrDefault(i => (string?)i.Attribute("name") == name)?
                    .Elements("image").SingleOrDefault(g => (string?)g.Attribute("name") == "static" &&
                        (string?)g.Attribute("direction") == angle);
            bool Matches(XElement? group, params string[] urls) =>
                group is not null && group.Attributes().All(a => a.Name.LocalName is "name" or "direction" or "width" or "height") &&
                group.Elements().Count() == urls.Length && group.Elements().All(e =>
                    e.Name.LocalName == "image" && !e.HasElements && e.Attributes().All(a => a.Name.LocalName is "url" or "offsetX" or "offsetY")) &&
                group.Elements().Select(e => (string?)e.Attribute("url")).SequenceEqual(urls, StringComparer.OrdinalIgnoreCase);
            var deck = folder + "standard/deco_bridge02_SW.png";
            var back = folder + "standard/deco_bridge01_rail_back_SW.png";
            var front = folder + "standard/deco_bridge01_rail_front_SW.png";
            if (!exact.Contains(deck) || !exact.Contains(back) || !exact.Contains(front)) continue;
            foreach (var angle in new[] { "SW", "SE", "NE", "NW" })
            {
                var donorBack = Group("bridge_right", angle);
                var donorFront = Group("bridge_right_rail", angle);
                if (!Matches(donorBack, deck, back) || !Matches(donorFront, front)) continue;
                for (var level = 2; level <= 4; level++)
                {
                    var missingBack = folder + $"deco_bridge_upgrade_0{level}/deco_bridge0{level}_rail_back_SW.png";
                    var missingFront = folder + $"deco_bridge_upgrade_0{level}/deco_bridge0{level}_rail_front_SW.png";
                    if (exact.Contains(missingBack) || exact.Contains(missingFront)) continue;
                    var targetBack = Group($"bridge_right_{level}", angle);
                    var targetFront = Group($"bridge_right_rail_{level}", angle);
                    if (!Matches(targetBack, deck, missingBack) || !Matches(targetFront, missingFront)) continue;
                    targetBack!.ReplaceWith(new XElement(donorBack!));
                    targetFront!.ReplaceWith(new XElement(donorFront!));
                    logger.LogInformation("Bridge level {Level}: standard visual pair for {Angle}; saved level unchanged", level, angle);
                }
            }
        }
    }

    // Archive audit: each sign atlas has four 88x45 frames; each spotlight
    // atlas has thirty 206x130 frames. Preserve offsets and the original cycle time.
    private static void RepairTheaterAtlases(XDocument doc, HashSet<string> exact, string root, ILogger logger)
    {
        const string folder = "assets/municipals/mun_theater/";
        foreach (var item in doc.Descendants("items").Elements("item").Where(i =>
                     (string?)i.Attribute("name") is "mun_theater" or "mun_theater_2"))
        foreach (var layer in item.Descendants("image").Where(i => (string?)i.Attribute("className") == "AnimatedBitmap"))
        {
            var assets = layer.Elements("asset").ToArray();
            if (assets.Length != 1 || (string?)assets[0].Attribute("name") != "base") continue;
            var path = (string?)assets[0].Attribute("url");
            if (path is null || exact.Contains(path)) continue;
            foreach (var angle in new[] { "SE", "SW" })
            {
                var sign = path == folder + $"mun_theater_sign_anim_{angle}_88x46.png";
                var spot = path == folder + $"mun_theater_spot_anim_{angle}_15_206x130.png";
                if (!sign && !spot) continue;
                if (!WholeNumber((string?)layer.Attribute("numFrames"), out var frames) ||
                    !WholeNumber((string?)layer.Attribute("frameWidth"), out var fw) ||
                    !WholeNumber((string?)layer.Attribute("frameHeight"), out var fh) ||
                    !WholeNumber((string?)layer.Attribute("fps"), out var fps) ||
                    (sign ? frames != 4 || fw != 88 || fh != 46 || fps != 4
                          : frames != 15 || fw != 206 || fh != 130 || fps != 9)) continue;
                var donor = folder + (sign ? $"mun_theater_sign_anim_{angle}.png" : $"mun_theater_spot_anim_{angle}_206x130.png");
                if (!exact.Contains(donor) ||
                    !TryReadAtlasDimensions(Path.Combine(root, donor), logger, out var w, out var h) ||
                    (sign ? w != 176 || h != 90 : w != 1236 || h != 650)) continue;
                assets[0].SetAttributeValue("url", donor);
                if (sign) layer.SetAttributeValue("frameHeight", 45);
                else { layer.SetAttributeValue("numFrames", 30); layer.SetAttributeValue("fps", 18); }
                logger.LogInformation("Theater atlas repaired with surviving same-orientation original: {Asset}", path);
            }
        }
    }

    // Explicit atlas names verified against the 2012 archive, not guessed by similarity.
    private static void RepairAuditedAtlasNames(XDocument doc, HashSet<string> exact, string root, ILogger logger)
    {
        (string From,string To,int Frames,int W,int H,int AtlasW,int AtlasH)[] rules = [
            ("assets/NPC/NPC_lumberjack/NE_lumber_walk_sprite31x36_31x36.png","assets/NPC/NPC_lumberjack/NE_lumber_walk_sprite31x36.png",24,31,36,155,180),
            ("assets/businesses/bus_advancedskihill/bus_advancedskihill_SE_animB_14_174x220.png","assets/businesses/bus_advancedskihill/bus_advancedskihill_SE_animB_174x220.png",14,174,220,1392,1760),
            ("assets/businesses/bus_advancedskihill/bus_advancedskihill_SE_animA_7_264x232.png","assets/businesses/bus_advancedskihill/bus_advancedskihill_SE_animA_264x232.png",7,264,232,2112,1624),
            ("assets/municipals/mun_soccerstadium/mun_soccerstadium_anim_flash_SW_8_268x92.png","assets/municipals/mun_soccerstadium/mun_soccerstadium_anim_flash_SW_268x92.png",8,268,92,1608,460),
            ("assets/municipals/mun_soccerstadium/mun_soccerstadium_anim_flash_SE_8_268x92.png","assets/municipals/mun_soccerstadium/mun_soccerstadium_anim_flash_SE_268x92.png",8,268,92,1608,460),
            ("assets/municipals/mun_birdsanctuary/SW_deco_birdsanctuary02_anim_15_176x140.png","assets/municipals/mun_birdsanctuary/SW_deco_birdsanctuary02_anim_30_176x140.png",15,176,140,1056,700),
        ];
        var byPath=rules.ToDictionary(r=>r.From,StringComparer.OrdinalIgnoreCase);
        foreach(var layer in doc.Descendants("image").Where(i=>(string?)i.Attribute("className") is "AnimatedBitmap" or "AniamtedBitmap"))
        {
            var assets=layer.Elements("asset").ToArray();
            if(assets.Length!=1 || (string?)assets[0].Attribute("url") is not {} path || exact.Contains(path) ||
                !byPath.TryGetValue(path,out var rule) || !exact.Contains(rule.To) ||
                !WholeNumber((string?)layer.Attribute("numFrames"),out var frames)||frames!=rule.Frames ||
                !WholeNumber((string?)layer.Attribute("frameWidth"),out var fw)||fw!=rule.W ||
                !WholeNumber((string?)layer.Attribute("frameHeight"),out var fh)||fh!=rule.H ||
                !TryReadAtlasDimensions(Path.Combine(root,rule.To),logger,out var w,out var h)||
                w!=rule.AtlasW||h!=rule.AtlasH)continue;
            assets[0].SetAttributeValue("url",rule.To);
            logger.LogInformation("Audited original atlas route: {Asset}",path);
        }
    }

    // The completed stage-3 upgrade image is the only surviving full amphitheater
    // composite. A static approximation for stages 3/4 only, not a concert animation.
    private static void RepairAmphitheaterVisuals(XDocument doc, HashSet<string> exact, string root, ILogger logger)
    {
        const string folder="assets/municipals/mun_amphitheater/";
        const string donor=folder+"amp_mun_amphitheater_stage_3_upgrade_SW.png";
        if(!exact.Contains(donor)||!TryReadAtlasDimensions(Path.Combine(root,donor),logger,out var w,out var h)||w!=319||h!=227)return;
        foreach(var item in doc.Descendants("items").Elements("item").Where(i=>(string?)i.Attribute("name") is "theater_amphitheater_3" or "theater_amphitheater_4"))
        foreach(var group in item.Elements("image").Where(g=>(string?)g.Attribute("name") is "static" or "plowed" or "planted"))
        {
            var direction=(string?)group.Attribute("direction");
            if(direction is not ("SW" or "SE")||group.Attributes().Any(a=>a.Name.LocalName is not ("name" or "direction" or "phase" or "width" or "height")))continue;
            var original=folder+"amp_mun_amphitheater_stage3_"+direction+".png";
            var urls=group.DescendantsAndSelf().Attributes("url").Select(a=>a.Value).ToArray();
            if(urls.Length==0||!urls.Contains(original,StringComparer.Ordinal)||urls.Any(u=>!u.StartsWith(folder,StringComparison.Ordinal)||exact.Contains(u)))continue;
            group.RemoveNodes();
            group.SetAttributeValue("width",319);group.SetAttributeValue("height",227);
            group.Add(new XElement("image",new XAttribute("type","building"),new XAttribute("url",donor),new XAttribute("offsetX",0),new XAttribute("offsetY",0)));
            logger.LogInformation("Static amphitheater approximation for {Item} {State} {Direction}",(string?)item.Attribute("name"),(string?)group.Attribute("name"),direction);
        }
    }

    public static byte[] Build(string root, ILogger logger)
    {
        var doc = XDocument.Load(Path.Combine(root, "gameSettings.xml"), LoadOptions.PreserveWhitespace);
        var installed = new CityVilleDotnet.Api.Middleware.InstalledAssetIndex(root);
        var assets = Directory.EnumerateFiles(Path.Combine(root, "assets"), "*", new EnumerationOptions
        {
            RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true
        }).Select(p => Path.GetRelativePath(root, p).Replace('\\','/'))
          .Where(p => !installed.IsInstalledCopy(p, Path.Combine(root, p))).ToArray();
        var exact = assets.ToHashSet(StringComparer.OrdinalIgnoreCase);
        RepairDamVisuals(doc, exact, logger);
        var verifiedArt = LocalArtwork.Index(root, logger);
        RepairEqualityAndBullVisuals(doc, exact, verifiedArt, logger);
        RepairFactoryParkAndBalloons(doc, exact, verifiedArt, logger);
        RepairOtherBalloons(doc, exact);
        RepairElectricCompany(doc, exact);
        RepairSimpleStaticOrientations(doc, exact, logger);
        RepairFoxShader(doc, exact, root, logger);
        RepairTheaterAtlases(doc, exact, root, logger);
        RepairAuditedAtlasNames(doc, exact, root, logger);
        RepairAmphitheaterVisuals(doc, exact, root, logger);
        RepairCollectionIcons(doc, exact, logger);
        RepairAlienShipVisuals(doc, exact, root, logger);
        RepairAgnosticHoodAndWaterTower(doc, exact, root, logger);
        var folders = assets.Where(p => Dimensions.IsMatch(p)).ToLookup(p => Path.GetDirectoryName(p)!, StringComparer.OrdinalIgnoreCase);
        var changed = 0;
        var otherAngles = 0;
        foreach (var image in doc.Descendants("image").Where(x => (string?)x.Attribute("className") is "AnimatedBitmap" or "AnimatedShaderBitmap" or "AniamtedBitmap"))
        {
            var atlases = image.Elements("asset").Where(a => Dimensions.IsMatch((string?)a.Attribute("url") ?? "")).ToArray();
            // Multiple quality atlases may have shared geometry; don't change one independently.
            if (atlases.Length != 1 || image.Elements("asset").Count() != 1) continue;
            var asset = atlases[0];
            var path = (string?)asset.Attribute("url");
            if (path is null || !path.StartsWith("assets/", StringComparison.Ordinal) ||
                path.Split('/').Any(p => p is "." or ".." || p.Contains('\\') || p.Contains(':')) || exact.Contains(path)) continue;
            if (!WholeNumber((string?)image.Attribute("numFrames"), out var frames) ||
                !WholeNumber((string?)image.Attribute("frameWidth"), out var originalW) ||
                !WholeNumber((string?)image.Attribute("frameHeight"), out var originalH)) continue;

            // The waterfall adapter reflects each cell without reversing the animation order.
            if (path == Middleware.WaterfallArt.FirstEast && exact.Contains(Middleware.WaterfallArt.FirstWest) &&
                frames == 10 && originalW == 60 && originalH == 66) continue;
            var stem = Stem(path);
            var candidates = folders[Path.GetDirectoryName(path)!]
                .Where(p => string.Equals(Stem(p), stem, StringComparison.OrdinalIgnoreCase) || SameOrientationFamily(stem, Stem(p)))
                .OrderBy(p => !string.Equals(Stem(p), stem, StringComparison.OrdinalIgnoreCase))
                .ThenBy(p => p, StringComparer.Ordinal);
            foreach (var candidate in candidates)
            {
                var dims = Dimensions.Match(candidate);
                if (!int.TryParse(dims.Groups[1].Value, out var w) || !int.TryParse(dims.Groups[2].Value, out var h) ||
                    w <= 0 || h <= 0 || Math.Abs((long)originalW - w) > 2 || Math.Abs((long)originalH - h) > 2) continue;
                if (!TryReadAtlasDimensions(Path.Combine(root, candidate), logger, out var aw, out var ah) ||
                    aw % w != 0 || ah % h != 0 || (long)(aw / w) * (ah / h) < frames) continue;

                asset.SetAttributeValue("url", candidate);
                image.SetAttributeValue("frameWidth", w);
                image.SetAttributeValue("frameHeight", h);
                changed++;
                if (!string.Equals(Stem(candidate), stem, StringComparison.OrdinalIgnoreCase)) otherAngles++;
                break;
            }
        }
        RepairEuroStadiumOverlays(doc, exact, logger);
        RepairGlassDanceClubOverlays(doc, exact, logger);
        RepairArea51AndWeddingOverlays(doc, exact, logger);
        LocalArtwork.FilterMissingEffects(doc, exact);
        LocalArtwork.RepairRescueArt(doc, exact, verifiedArt);
        RepairTicketBooth(doc, exact, root, logger);
        RepairBridgeVisualPairs(doc, exact, logger);
        logger.LogInformation("Visual compatibility XML: repaired {Count} animation references ({Angles} alternate orientations)", changed, otherAngles);
        using var stream = new MemoryStream();
        doc.Save(stream, SaveOptions.DisableFormatting);
        return stream.ToArray();
    }
}
