using System.Buffers.Binary;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using SkiaSharp;

namespace CityVilleDotnet.Api.Middleware;

// These three display contexts have different anchors, aspect ratios and sources.
internal sealed record CropMasteryArt(string Source, string Role, int Width, int Height, bool Mirror = false, int Level = 0)
{
    private static readonly Regex Stars = new(@"\.([123])star\.png\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static bool Plot(string path) =>
        path.StartsWith("/assets/crops/", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith("/assets/crops_water/", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith("/assets/kaboom/plot_bubblegum/", StringComparison.OrdinalIgnoreCase);

    public static bool Relevant(string path) =>
        path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) &&
        (path.StartsWith("/assets/feed_virals/crop_mastery/", StringComparison.OrdinalIgnoreCase) ||
         Plot(path) && (path.Contains("/mastery_rewards/", StringComparison.OrdinalIgnoreCase) ||
                        path.Contains("/crop_mastery/", StringComparison.OrdinalIgnoreCase)));

    private static bool Static(XElement e) => !e.DescendantsAndSelf().Any(n =>
        n.Attribute("numFrames") != null || n.Attribute("frameWidth") != null ||
        n.Attribute("frameHeight") != null || (string?)n.Attribute("className") == "AnimatedBitmap");

    public static Dictionary<string, CropMasteryArt> Index(XDocument game, string root, Func<string?, string?> path)
    {
        var result = new Dictionary<string, CropMasteryArt>(StringComparer.OrdinalIgnoreCase);
        var rejected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var feeds = new Dictionary<string, CropMasteryArt?>(StringComparer.Ordinal);
        void Add(string url, CropMasteryArt art)
        {
            if (result.TryGetValue(url, out var prior) && prior != art) rejected.Add(url);
            else result.TryAdd(url, art);
        }

        foreach (var item in game.Root!.Elements("items").Elements("item"))
        {
            var type = (string?)item.Attribute("type");
            if (type is not ("decoration" or "plot_contract")) continue;
            var icons = item.Elements("image").Where(i => (string?)i.Attribute("name") == "icon").Take(2).ToList();
            if (icons.Count != 1 || !Static(icons[0]) || path((string?)icons[0].Attribute("url")) is not { } icon ||
                !Plot(icon)) continue;

            if (type == "plot_contract")
            {
                foreach (var level in item.Elements("mastery"))
                {
                    if ((string?)level.Attribute("feedImage") is not { Length: > 0 } id ||
                        !int.TryParse((string?)level.Attribute("level"), out int rank) || rank is < 1 or > 3 ||
                        !id.EndsWith("_" + rank, StringComparison.Ordinal)) continue;
                    var art = new CropMasteryArt(icon, "crop-mastery-stars", 90, 90, Level: rank);
                    if (feeds.TryGetValue(id, out var prior) && prior != art) feeds[id] = null;
                    else feeds.TryAdd(id, art);
                }
                continue;
            }

            if (item.Element("sizeX")?.Value != "1" || item.Element("sizeY")?.Value != "1" || !Relevant(icon)) continue;
            bool SameFolder(string? url) => url != null && Relevant(url) && url != icon &&
                Path.GetDirectoryName(url) == Path.GetDirectoryName(icon);
            var signs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var group in item.Elements("image").Where(i => (string?)i.Attribute("name") == "static"))
            {
                var direction = (string?)group.Attribute("direction");
                var layers = group.Elements("image").Take(2).ToArray();
                if (layers.Length != 1 || direction is not ("SW" or "SE") || !Static(group) ||
                    path((string?)layers[0].Attribute("url")) is not { } url || !SameFolder(url) ||
                    !url.EndsWith("_" + direction + ".png", StringComparison.OrdinalIgnoreCase) ||
                    !int.TryParse((string?)group.Attribute("width"), out var w) || w is < 124 or > 126 ||
                    !int.TryParse((string?)group.Attribute("height"), out var h) || h is < 82 or > 84) continue;
                Add(url, new(icon, "crop-mastery-sign", w, h, direction == "SE"));
                signs.Add(url);
            }
            if (signs.Count == 0) continue;
            foreach (var image in item.Elements("image").Where(i => (string?)i.Attribute("name") == "levelUpIcon"))
            {
                if (Static(image) && path((string?)image.Attribute("url")) is { } url &&
                    SameFolder(url) && !signs.Contains(url))
                    Add(url, new(icon, "crop-mastery-award", 114, 129));
            }
        }

        var file = Path.Combine(root, "creatives.xml");
        if (File.Exists(file) && feeds.Count > 0)
        {
            try
            {
                var creatives = XDocument.Load(file);
                foreach (var media in creatives.Descendants("media"))
                {
                    if ((string?)media.Attribute("type") != "image" || !Static(media) ||
                        (string?)media.Attribute("imageID") is not { } id ||
                        path((string?)media.Attribute("src")) is not { } url || !Relevant(url) ||
                        !feeds.TryGetValue(id, out var art) || art == null) continue;
                    var match = Stars.Match(url);
                    if (match.Success && match.Groups[1].Value == art.Level.ToString()) Add(url, art);
                }
            }
            catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
            {
                // Optional feed data should not prevent loading map decorations.
            }
        }
        foreach (var pathToSkip in rejected) result.Remove(pathToSkip);
        return result;
    }

    public byte[]? Render(byte[] png)
    {
        if (png.Length is < 33 or > 1_000_000 ||
            !png.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ||
            BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(8)) != 13 || !png.AsSpan(12, 4).SequenceEqual("IHDR"u8) ||
            png.AsSpan().IndexOf("acTL"u8) >= 0) return null;
        int w = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)), h = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20));
        if (w is < 32 or > 128 || h is < 32 or > 128 ||
            Level == 0 && (w, h) is not ((75, 75) or (75, 76) or (64, 64) or (66, 92))) return null;
        using var image = SKBitmap.Decode(png);
        if (image == null || image.Width != w || image.Height != h) return null;
        using var output = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(output);
        canvas.Clear(SKColors.Transparent);
        using var paint = new SKPaint { IsAntialias = true };
        var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
        if (Role == "crop-mastery-sign")
        {
            // The surviving one-tile sign has its post near x=36, not at the canvas midpoint.
            float anchor = Mirror ? 37 : 36;
            float scale = Math.Min(1f, Math.Min((Height - 4f) / h, (anchor * 2 - 2) / w));
            paint.Color = new SKColor(46, 36, 21, 68);
            canvas.DrawOval(SKRect.Create(anchor - 10, Height - 8, Width - anchor + 7, 7), paint);
            canvas.Translate(anchor, Height - 3f);
            if (Mirror) canvas.Scale(-1, 1);
            canvas.DrawBitmap(image, SKRect.Create(-w * scale / 2, -h * scale, w * scale, h * scale), sampling);
        }
        else
        {
            float cx = Width / 2f, cy = Level == 0 ? 53 : 34;
            var scale = Math.Min(1f, Math.Min((Width - 8f) / w, (Level == 0 ? 90f : 62f) / h));
            canvas.DrawBitmap(image, SKRect.Create(cx - w * scale / 2, cy - h * scale / 2, w * scale, h * scale), sampling);
            float y = Height - 13;
            paint.Color = new SKColor(95, 52, 20);
            canvas.DrawRoundRect(SKRect.Create(cx - 34, y - 10, 68, 21), 9, 9, paint);
            paint.Color = new SKColor(151, 89, 36);
            canvas.DrawRoundRect(SKRect.Create(cx - 32, y - 8, 64, 16), 7, 7, paint);
            for (int i = 0; i < 3; i++)
            {
                bool lit = Level == 0 || i < Level;
                float x = cx + (i - 1) * 21;
                Star(canvas, paint, x, y + 1, 10, new SKColor(85, 46, 17));
                Star(canvas, paint, x, y, 9, lit ? new SKColor(255, 246, 155) : new SKColor(109, 64, 29));
                if (lit) Star(canvas, paint, x, y + 0.7f, 7.5f, new SKColor(255, 190, 15));
            }
        }
        using var snapshot = SKImage.FromBitmap(output);
        using var data = snapshot.Encode(SKEncodedImageFormat.Png, 100);
        return data?.ToArray();
    }

    private static void Star(SKCanvas canvas, SKPaint paint, float x, float y, float radius, SKColor color)
    {
        using var star = new SKPathBuilder();
        star.MoveTo(x, y - radius);
        for (int i = 1; i < 10; i++)
        {
            float angle = MathF.PI * i / 5;
            float r = i % 2 == 0 ? radius : radius * 0.48f;
            star.LineTo(x + r * MathF.Sin(angle), y - r * MathF.Cos(angle));
        }
        star.Close();
        paint.Color = color;
        using var path = star.Detach();
        canvas.DrawPath(path, paint);
    }
}
