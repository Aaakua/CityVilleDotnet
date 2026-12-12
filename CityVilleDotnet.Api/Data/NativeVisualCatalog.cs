using System.Xml.Linq;

namespace CityVilleDotnet.Api.Data;

// Preserve the source layer ordering and raw geometry. Do not infer the
// direction/state mapping or the original Flash sprite anchor transform here.
public sealed class NativeVisualCatalog
{
    private readonly Dictionary<string, NativeVisualItem> _items;
    private NativeVisualCatalog(Dictionary<string, NativeVisualItem> items) => _items = items;

    public static NativeVisualCatalog Read(byte[] bytes)
    {
        using var source = new MemoryStream(bytes, writable: false);
        var doc = XDocument.Load(source);
        var items = new Dictionary<string, NativeVisualItem>(StringComparer.Ordinal);
        foreach (var element in doc.Root?.Element("items")?.Elements("item") ?? Enumerable.Empty<XElement>())
        {
            var name = (string?)element.Attribute("name");
            if (string.IsNullOrWhiteSpace(name)) continue;
            var groups = element.Elements("image").Select(group => new NativeVisualGroup(
                (string?)group.Attribute("name"), (string?)group.Attribute("direction"),
                (string?)group.Attribute("width"), (string?)group.Attribute("height"),
                group.Elements("image").Select(layer => new NativeVisualLayer(
                    (string?)layer.Attribute("className"), (string?)layer.Attribute("offsetX"),
                    (string?)layer.Attribute("offsetY"), (string?)layer.Attribute("hotX"),
                    (string?)layer.Attribute("hotY"), (string?)layer.Attribute("numFrames"),
                    (string?)layer.Attribute("frameWidth"), (string?)layer.Attribute("frameHeight"),
                    layer.DescendantsAndSelf().Attributes("url").Select(a => a.Value)
                        .Where(IsLocalPng).Distinct(StringComparer.Ordinal).ToArray())).ToArray())).ToArray();
            items.TryAdd(name, new NativeVisualItem(name, (string?)element.Attribute("extends"),
                (string?)element.Element("sizeX") ?? (string?)element.Attribute("sizeX"),
                (string?)element.Element("sizeY") ?? (string?)element.Attribute("sizeY"), groups));
        }
        return new NativeVisualCatalog(items);
    }

    // Only same-origin relative PNGs. Raw paths are metadata, not proof
    // that a file exists; inherited/variant/theme resolution is future work.
    private static bool IsLocalPng(string path) =>
        path.StartsWith("assets/", StringComparison.Ordinal) &&
        path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) &&
        path.Split('/').All(p => p.Length > 0 && p is not ("." or "..") &&
            !p.Any(c => char.IsControl(c) || c is '\\' or ':' or '%' or '?' or '#'));

    public NativeVisualItem[] ForItems(IEnumerable<string> names) =>
        names.Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal)
            .Where(_items.ContainsKey).Select(n => _items[n]).ToArray();
}

public sealed record NativeVisualItem(string Name,string? Extends,string? SizeX,string? SizeY,NativeVisualGroup[] Groups);
public sealed record NativeVisualGroup(string? Name,string? Direction,string? Width,string? Height,NativeVisualLayer[] Layers);
public sealed record NativeVisualLayer(string? ClassName,string? OffsetX,string? OffsetY,string? HotX,string? HotY,
    string? NumFrames,string? FrameWidth,string? FrameHeight,string[] Assets);
