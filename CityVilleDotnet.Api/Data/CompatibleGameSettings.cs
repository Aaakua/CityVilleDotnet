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
    private static void RepairEqualityAndBullVisuals(XDocument doc, HashSet<string> exact, ILogger logger)
    {
        void ReplaceMissing(XElement item, string path, int width, int height, int offsetX, int offsetY, bool building)
        {
            if (!exact.Contains(path)) return;
            foreach (var group in item.Elements("image").Where(e => (string?)e.Attribute("name") == "static"))
            {
                var urls = group.DescendantsAndSelf().Attributes("url").ToArray();
                if (urls.Length == 0 || urls.Any(a => exact.Contains(a.Value))) continue;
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
                case "deco_buckingbull":
                    ReplaceMissing(item, "assets/decorations/deco_buckingbull/deco_buckingbull01_icon.png", 75, 75, 0, 0, false);
                    break;
            }
        }
    }

    public static byte[] Build(string root, ILogger logger)
    {
        var doc = XDocument.Load(Path.Combine(root, "gameSettings.xml"), LoadOptions.PreserveWhitespace);
        var assets = Directory.EnumerateFiles(Path.Combine(root, "assets"), "*", new EnumerationOptions
        {
            RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true
        }).Select(p => Path.GetRelativePath(root, p).Replace('\\','/')).ToArray();
        var exact = assets.ToHashSet(StringComparer.OrdinalIgnoreCase);
        RepairDamVisuals(doc, exact, logger);
        RepairEqualityAndBullVisuals(doc, exact, logger);
        var folders = assets.Where(p => Dimensions.IsMatch(p)).ToLookup(p => Path.GetDirectoryName(p)!, StringComparer.OrdinalIgnoreCase);
        var changed = 0;
        var otherAngles = 0;
        foreach (var image in doc.Descendants("image").Where(x => (string?)x.Attribute("className") is "AnimatedBitmap" or "AnimatedShaderBitmap" or "AniamtedBitmap"))
        {
            var atlases = image.Elements("asset").Where(a => Dimensions.IsMatch((string?)a.Attribute("url") ?? "")).ToArray();
            // Multiple quality atlases may have shared geometry; don't change one independently.
            if (atlases.Length != 1) continue;
            var asset = atlases[0];
            var path = (string?)asset.Attribute("url");
            if (path is null || !path.StartsWith("assets/", StringComparison.Ordinal) ||
                path.Split('/').Any(p => p is "." or ".." || p.Contains('\\') || p.Contains(':')) || exact.Contains(path)) continue;
            if (!WholeNumber((string?)image.Attribute("numFrames"), out var frames) ||
                !WholeNumber((string?)image.Attribute("frameWidth"), out var originalW) ||
                !WholeNumber((string?)image.Attribute("frameHeight"), out var originalH)) continue;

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
                using var fs = File.OpenRead(Path.Combine(root, candidate));
                if (fs.Length < 24) continue;
                var header = new byte[24];
                fs.ReadExactly(header);
                if (!header.AsSpan(0,8).SequenceEqual(new byte[] { 137,80,78,71,13,10,26,10 })) continue;
                var aw = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16,4));
                var ah = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20,4));
                if (aw <= 0 || ah <= 0 || aw % w != 0 || ah % h != 0 || (long)(aw / w) * (ah / h) < frames) continue;

                asset.SetAttributeValue("url", candidate);
                image.SetAttributeValue("frameWidth", w);
                image.SetAttributeValue("frameHeight", h);
                changed++;
                if (!string.Equals(Stem(candidate), stem, StringComparison.OrdinalIgnoreCase)) otherAngles++;
                break;
            }
        }
        logger.LogInformation("Visual compatibility XML: repaired {Count} animation references ({Angles} alternate orientations)", changed, otherAngles);
        using var stream = new MemoryStream();
        doc.Save(stream, SaveOptions.DisableFormatting);
        return stream.ToArray();
    }
}
