using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace CityVilleDotnet.Api.Data;

// The private atlas is optional. Index only the reviewed families, never generic assets.
public static class LocalArtwork
{
    private sealed record Sprite(string path, int width, int height, string sha256, string source);

    internal static bool ReviewedPath(string path) =>
        Regex.IsMatch(path, @"\Aassets/(?:keys/key_land_hillside/|citysign/(?:letters/)?|malls/mall_solar/|broadway/bro_broadway01/|missions/broadway_theatre3_)[A-Za-z0-9_]+\.png\z") ||
        Regex.IsMatch(path, @"\Aassets/missions/(?:wonder_crafting[0-3]|vesuvius[1-3]|place_glass_pyramid|hot_air_balloon_repair_patch0)_icon\.png\z") ||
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
