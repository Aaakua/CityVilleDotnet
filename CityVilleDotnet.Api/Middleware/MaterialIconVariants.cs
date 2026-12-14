using System.Buffers.Binary;
using System.Text.RegularExpressions;
using System.Xml;
using SkiaSharp;

namespace CityVilleDotnet.Api.Middleware;

// Only resolve declared UI paths. A square filename by itself could be a map frame.
internal sealed class MaterialIconVariants(string root, ILogger logger)
{
    private const string Feed = "/assets/feed_virals/";
    private const string Materials = "/assets/municipals/mun_material_icons/";
    private static readonly Regex Suffix = new(@"_(64x64|75x75|90x90)(_burst)?\.png\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Frame = new(@"_(anim|walk|sw|se|nw|ne)(_|/|$)|_\d+$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Square = new(@"(?<![\dx])(50|60|64|70|74|75|90)(?:x\1)?(?:_burst)?\.png\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Dimension = new(@"\d+x\d+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private sealed record Catalog(HashSet<string> Paths, Dictionary<string, string?> Siblings, HashSet<string> Excluded);
    private readonly Lazy<Catalog> _paths = new(() => Index(root, logger));

    private static Catalog Index(string root, ILogger logger)
    {
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var siblings = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var images = new List<(string Path, string? Role)>();
        void AddSiblings()
        {
            var icons = images.Where(i => i.Role == "icon").ToArray();
            foreach (var (target, role) in images)
            {
                if (role == "icon") continue;
                var source = icons.Length == 1 ? icons[0].Path : null;
                if (siblings.TryGetValue(target, out var prior) && prior != source)
                    siblings[target] = null;
                else siblings.TryAdd(target, source);
            }
            images.Clear();
        }
        foreach (var file in new[] { "settings.xml", "gameSettings.xml", "questSettings.xml", "creatives.xml" })
        {
            var path = Path.Combine(root, file);
            if (!File.Exists(path)) continue;
            try
            {
                using var xml = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
                int material = -1;
                while (xml.Read())
                {
                    if (xml.Depth <= material)
                    {
                        AddSiblings();
                        material = -1;
                    }
                    if (xml.NodeType != XmlNodeType.Element) continue;
                    if (material < 0 && xml.Name == "item" && xml["placeable"] == "false" &&
                        xml["type"] is "tool" or "quest_item" or "neighborhood_part" or "mall_part" or "genericItem" or "doober")
                        material = xml.Depth;

                    string? route = xml.Name switch
                    {
                        "media" when xml["type"] == "image" => xml["src"],
                        "userstoryaction" when xml["type"] == "item" => xml["image"],
                        "task" => xml["icon_url"],
                        "reward" => xml["url"],
                        "component" => xml["icon"],
                        "image" => xml["url"],
                        _ => null
                    };
                    if (route is null || !route.StartsWith("assets/", StringComparison.OrdinalIgnoreCase) ||
                        !route.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                    if (xml["numFrames"] != null || xml["frameWidth"] != null || xml["frameHeight"] != null ||
                        (xml.Name == "image" && (material < 0 || xml.Depth != material + 1 ||
                            xml["name"] is not ("initial" or "icon" or "small_icon"))))
                        excluded.Add("/" + route);
                    else
                    {
                        if (Suffix.IsMatch(route)) paths.Add("/" + route);
                        if (xml.Name == "image") images.Add(("/" + route, xml["name"]));
                    }
                }
            }
            catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "Disabling material variants due to incomplete UI index in {File}", file);
                return new([], new(StringComparer.OrdinalIgnoreCase), []);
            }
        }
        paths.ExceptWith(excluded);
        foreach (var (target, source) in siblings.ToArray())
            if (excluded.Contains(target) || source == null || excluded.Contains(source))
                siblings.Remove(target);
        return new(paths, siblings, excluded);
    }

    public byte[]? Resolve(string request)
    {
        if (!request.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return null;
        var catalog = _paths.Value;
        var match = Suffix.Match(request);
        // Some inventory paths have no size suffix or use a different name entirely.
        // Accept only an unambiguous icon in the same non-placeable item.
        if (catalog.Siblings.TryGetValue(request, out var icon) && icon != null &&
            !Frame.IsMatch(request) && !Frame.IsMatch(icon) &&
            !request.Equals(icon, StringComparison.OrdinalIgnoreCase))
        {
            var requested = Square.Match(request);
            var original = Square.Match(icon);
            if ((!requested.Success || !Frame.IsMatch(request[..requested.Index].TrimEnd('_'))) &&
                (!original.Success || !Frame.IsMatch(icon[..original.Index].TrimEnd('_'))) &&
                (requested.Success || !Dimension.IsMatch(request)) &&
                (original.Success || !Dimension.IsMatch(icon)) &&
                Read(icon, original.Success ? int.Parse(original.Groups[1].Value) : 0,
                    requested.Success ? int.Parse(requested.Groups[1].Value) : 64) is { } sibling) return sibling;
        }
        if (!match.Success || !catalog.Paths.Contains(request)) return null;
        var stem = request[..match.Index];
        if (Frame.IsMatch(stem)) return null;
        int target = int.Parse(match.Groups[1].Value[..2]);
        bool burst = match.Groups[2].Success;
        foreach (var prefix in Prefixes(stem))
        {
            // Prefer the requested style and the largest matching source. Never enlarge pixels.
            foreach (bool decorated in new[] { burst, !burst })
            foreach (int size in new[] { 90, 75, 64 })
            {
                if (prefix == stem && size == target && decorated == burst) continue;
                var candidate = $"{prefix}_{size}x{size}{(decorated ? "_burst" : "")}.png";
                if (!catalog.Excluded.Contains(candidate) && Read(candidate, size, target) is { } bytes) return bytes;
            }
        }
        return null;
    }

    private byte[]? Read(string candidate, int size, int target)
    {
        var file = FallbackAssetMiddleware.FindCaseInsensitiveAsset(root, candidate);
        if (file is null) return null;
        try { return Render(file, size, target); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            logger.LogDebug(ex, "Invalid local material icon for {Candidate}", candidate);
            return null;
        }
    }

    private static IEnumerable<string> Prefixes(string stem)
    {
        yield return stem;
        // These two flat archives share the viral_* naming convention.
        var slash = stem.LastIndexOf('/') + 1;
        var name = stem[slash..];
        if (!name.StartsWith("viral_", StringComparison.OrdinalIgnoreCase)) yield break;
        var dir = stem[..slash];
        if (dir.Equals(Feed, StringComparison.OrdinalIgnoreCase)) yield return Materials + name;
        if (dir.Equals(Materials, StringComparison.OrdinalIgnoreCase)) yield return Feed + name;
    }

    private static byte[]? Render(string file, int size, int target)
    {
        using var stream = File.OpenRead(file);
        if (stream.Length is < 33 or > 1048576) return null;
        byte[] bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        if (size == 0) size = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16));
        if (size is not (50 or 60 or 64 or 70 or 74 or 75 or 90) ||
            !bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ||
            BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(8)) != 13 ||
            !bytes.AsSpan(12, 4).SequenceEqual("IHDR"u8) ||
            BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16)) != size ||
            BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20)) != size ||
            bytes.AsSpan().IndexOf("acTL"u8) >= 0) return null;

        using var source = SKBitmap.Decode(bytes);
        if (source is null || source.Width != size || source.Height != size) return null;
        if (size == target) return bytes;
        using var result = new SKBitmap(target, target);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        int draw = Math.Min(size, target), offset = (target - draw) / 2;
        canvas.DrawBitmap(source, SKRect.Create(offset, offset, draw, draw),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var image = SKImage.FromBitmap(result);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data?.ToArray();
    }
}
