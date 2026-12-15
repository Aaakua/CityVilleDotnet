using System.Buffers.Binary;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using SkiaSharp;

namespace CityVilleDotnet.Api.Middleware;

// Only UI portraits explicitly named by an item. Never interpret a map layer as a UI target.
internal sealed record CatalogPortrait(string Icon, string? Building, int Width, int Height)
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly Regex Size = new(@"_(?:icon|up)?(104|125x140|150ui|200|85)(?:_?icon)?(?:_SW)?\.png\z", Options);
    private static readonly Regex Label = new(@"_(?:(?:up)?(?:104|125x140|150ui|200|85|75|60|64)(?:_?icon)?|icon(?:104|75|60|64)?|SW)(?=_|\z)", Options);

    private static string Stem(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        if (name.StartsWith("scratch_", StringComparison.OrdinalIgnoreCase)) name = name[8..];
        return Label.Replace(name, "").Replace("_", "").ToLowerInvariant();
    }

    private static bool Matches(string target, string source) =>
        Path.GetDirectoryName(target) == Path.GetDirectoryName(source) &&
        !StringComparer.OrdinalIgnoreCase.Equals(target, source) &&
        Stem(target).Length > 3 && Stem(target) == Stem(source);

    private static bool Animated(XElement node) =>
        node.Attribute("numFrames") != null || node.Attribute("frameWidth") != null ||
        node.Attribute("frameHeight") != null || (string?)node.Attribute("className") == "AnimatedBitmap";

    public static Dictionary<string, CatalogPortrait> Index(XDocument game, Func<string?, string?> path)
    {
        var portraits = new Dictionary<string, CatalogPortrait>(StringComparer.OrdinalIgnoreCase);
        var blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in game.Descendants("items").Elements("item"))
        {
            var images = item.Elements("image").ToArray();
            foreach (var layer in images.Where(i => (string?)i.Attribute("name") != "large_icon" ||
                                                    Animated(i) || i.HasElements))
                foreach (var url in layer.DescendantsAndSelf().Attributes("url"))
                    if (path(url.Value) is { } p) blocked.Add(p);

            var urls = images.Where(i => (string?)i.Attribute("name") == "large_icon").Attributes("url")
                .Concat(item.Elements("displayedStats").Elements("stat")
                    .Where(s => (string?)s.Attribute("type") == "picture").Attributes("value"));
            foreach (var attr in urls)
            {
                if (path(attr.Value) is not { } target) continue;
                var match = Size.Match(target);
                if (!match.Success) continue;
                var icons = images.Where(i => (string?)i.Attribute("name") == "icon" &&
                    !i.HasElements && !Animated(i)).Attributes("url").Select(a => path(a.Value)).Distinct().ToArray();
                if (icons.Length != 1 || icons[0] is not { } icon || !Matches(target, icon))
                {
                    blocked.Add(target);
                    continue;
                }

                // A complete south-west drawing provides more detail than an enlarged icon.
                // Exclude layered buildings, shadow-only layers, effects and unrelated stages.
                var models = images.Where(i => (string?)i.Attribute("name") == "static" &&
                        (string?)i.Attribute("direction") == "SW" && !Animated(i) && i.Elements("image").Count() == 1)
                    .SelectMany(i => i.Elements("image"))
                    .Where(i => !i.HasElements && !Animated(i) && (string?)i.Attribute("type") is null or "building")
                    .Attributes("url").Select(a => path(a.Value))
                    .Where(p => p != null && p.EndsWith("_SW.png", StringComparison.OrdinalIgnoreCase) && Matches(target, p))
                    .Distinct().ToArray();
                var (width, height) = match.Groups[1].Value.ToLowerInvariant() switch
                {
                    "125x140" => (125, 140),
                    "150ui" => (150, 150),
                    "200" => (200, 200),
                    "85" => (85, 85),
                    _ => (104, 104)
                };
                var entry = new CatalogPortrait(icon, models.Length == 1 ? models[0] : null, width, height);
                if (portraits.TryGetValue(target, out var other))
                {
                    if (other.Icon != icon) blocked.Add(target);
                    else if (entry.Building != other.Building) portraits[target] = other with { Building = null };
                }
                else portraits.Add(target, entry);
            }
        }
        foreach (var url in blocked) portraits.Remove(url);
        return portraits;
    }

    internal static SKBitmap? Decode(string root, string? url)
    {
        if (url is null || FallbackAssetMiddleware.FindCaseInsensitiveAsset(root, url) is not { } file)
            return null;
        try
        {
            if (new FileInfo(file).Length is < 33 or > 4194304) return null;
            var bytes = File.ReadAllBytes(file);
            if (bytes.Length < 33 || !bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ||
                !bytes.AsSpan(12, 4).SequenceEqual("IHDR"u8)) return null;
            int w = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4));
            int h = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4));
            if (w is < 1 or > 2048 || h is < 1 or > 2048) return null;
            return SKBitmap.Decode(bytes);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    public byte[]? Render(string root, out bool usedModel)
    {
        using var icon = Decode(root, Icon);
        using var model = Decode(root, Building);
        usedModel = model != null && (icon == null || Math.Max(model.Width, model.Height) > Math.Max(icon.Width, icon.Height));
        var source = usedModel ? model : icon;
        if (source == null) return null;
        using var target = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(target);
        canvas.Clear(SKColors.Transparent);
        var scale = Math.Min(1f, Math.Min((Width - 4f) / source.Width, (Height - 4f) / source.Height));
        int w = Math.Max(1, (int)MathF.Round(source.Width * scale));
        int h = Math.Max(1, (int)MathF.Round(source.Height * scale));
        canvas.DrawBitmap(source, SKRect.Create((Width - w) / 2, (Height - h) / 2, w, h),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var image = SKImage.FromBitmap(target);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
