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
                (string?)element.Element("sizeY") ?? (string?)element.Attribute("sizeY"), groups)
            {
                Gates = element.Element("gates")?.Elements("gate").Select(gate => new NativeGate(
                    (string?)gate.Attribute("name"), (string?)gate.Attribute("type"), (string?)gate.Attribute("data"),
                    gate.Elements("key").Select(key => new NativeGateKey(
                        (string?)key.Attribute("name"), (string?)key.Attribute("amount"), (string?)key.Attribute("viral"),
                        (string?)key.Attribute("keepOnComplete"), (string?)key.Attribute("removeAllOnComplete"))).ToArray())).ToArray() ?? [],
                UpgradeTarget = (string?)element.Element("upgrade")?.Attribute("item"),
                UpgradePrice = (string?)element.Element("upgrade")?.Attribute("cashcost")
            });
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
    // Only explicit XML targets are followed. This is not an eligibility
    // calculation, an inherited upgrade resolver or a gameplay operation.
    public NativeUpgradeChain[] ForUpgradeChains(IEnumerable<string> roots)
    {
        var result = new List<NativeUpgradeChain>();
        foreach (var root in roots.Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal))
        {
            if (!_items.TryGetValue(root, out var first) || string.IsNullOrWhiteSpace(first.UpgradeTarget)) continue;
            var steps = new List<NativeUpgradeStep>();
            var seen = new HashSet<string>(StringComparer.Ordinal) { root };
            var current = first;
            var status = "end";
            while (!string.IsNullOrWhiteSpace(current.UpgradeTarget))
            {
                var target = current.UpgradeTarget;
                if (steps.Count >= 32) { status = "limit"; break; }
                steps.Add(new NativeUpgradeStep(current.Name, target, current.UpgradePrice));
                if (!seen.Add(target)) { status = "cycle"; break; }
                if (!_items.TryGetValue(target, out var next)) { status = "missing"; break; }
                current = next;
            }
            result.Add(new NativeUpgradeChain(root, steps.ToArray(), status));
        }
        return result.ToArray();
    }

}

public sealed record NativeUpgradeStep(string From,string Target,string? Price);
public sealed record NativeUpgradeChain(string Root,NativeUpgradeStep[] Steps,string Status);

public sealed record NativeVisualItem(string Name,string? Extends,string? SizeX,string? SizeY,NativeVisualGroup[] Groups)
{
    public NativeGate[] Gates { get; init; } = [];
    public string? UpgradeTarget { get; init; }
    public string? UpgradePrice { get; init; }
}
public sealed record NativeGate(string? Name,string? Type,string? Data,NativeGateKey[] Keys);
public sealed record NativeGateKey(string? Name,string? Amount,string? Viral,string? KeepOnComplete,string? RemoveAllOnComplete);
public sealed record NativeVisualGroup(string? Name,string? Direction,string? Width,string? Height,NativeVisualLayer[] Layers);
public sealed record NativeVisualLayer(string? ClassName,string? OffsetX,string? OffsetY,string? HotX,string? HotY,
    string? NumFrames,string? FrameWidth,string? FrameHeight,string[] Assets);
