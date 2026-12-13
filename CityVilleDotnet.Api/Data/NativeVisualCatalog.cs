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
        var rects=(doc.Root?.Element("worldRects")?.Elements("worldRect")??[]).Where(r=>r.Attribute("name") is not null).ToLookup(r=>(string)r.Attribute("name")!,StringComparer.Ordinal);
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
                        .Where(IsLocalPng).Distinct(StringComparer.Ordinal).ToArray())
                    {
                        Fps=(string?)layer.Attribute("fps"),Type=(string?)layer.Attribute("type"),
                        AssetRoles=layer.Elements("asset").Where(a=>IsLocalPng((string?)a.Attribute("url")??""))
                            .Select(a=>new NativeVisualAsset((string?)a.Attribute("name"),(string)a.Attribute("url")!)).ToArray()
                    }).ToArray())
                {
                    Phase=(string?)group.Attribute("phase"),
                    Hotspots=group.Elements("hotspots").Elements("hotspot").Select(h=>new NativeHotspot((string?)h.Attribute("x"),(string?)h.Attribute("y"))).ToArray()
                }).ToArray();
            items.TryAdd(name, new NativeVisualItem(name, (string?)element.Attribute("derivesFrom") ?? (string?)element.Attribute("extends"),
                (string?)element.Element("sizeX") ?? (string?)element.Attribute("sizeX"),
                (string?)element.Element("sizeY") ?? (string?)element.Attribute("sizeY"), groups)
            {
                Gates = element.Element("gates")?.Elements("gate").Select(gate => new NativeGate(
                    (string?)gate.Attribute("name"), (string?)gate.Attribute("type"), (string?)gate.Attribute("data"),
                    gate.Elements("key").Select(key => new NativeGateKey(
                        (string?)key.Attribute("name"), (string?)key.Attribute("amount"), (string?)key.Attribute("viral"),
                        (string?)key.Attribute("keepOnComplete"), (string?)key.Attribute("removeAllOnComplete"))).ToArray())
                    {
                        References=gate.Elements("gateList").Elements("key").Select(key=>new NativeGateReference(
                            (string?)key.Attribute("name"),(string?)key.Attribute("amount"))).ToArray(),
                        Time=(string?)gate.Attribute("time"),CashCost=(string?)gate.Attribute("cashCost"),
                        DynamicTuning=(string?)gate.Attribute("dynamicTuning"),LoadType=(string?)gate.Attribute("loadType")
                    }).ToArray() ?? [],
                UpgradeTarget = (string?)element.Element("upgrade")?.Attribute("item"),
                UpgradePrice = (string?)element.Element("upgrade")?.Attribute("cashcost"),
                PowerRule=ReadPowerRule(element),
                MacroLayout=ReadMacroLayout(element,rects),
                CompositePreview=name=="macro_keys_dubai"?"assets/keys/key_dubaiisland/key_dubaiisland_SW.png":null
            });
        }
        return new NativeVisualCatalog(items);
    }

    private static NativePowerRule? ReadPowerRule(XElement item)
    {
        var mechanics=item.Elements("mechanics").Elements("gameEventMechanics")
            .Where(g=>(string?)g.Attribute("gameMode")=="load").Elements("mechanic")
            .Where(m=>(string?)m.Attribute("type")=="streakData").ToArray();
        if(mechanics.Length==0)return null;
        if(mechanics.Length!=1)return new NativePowerRule("ambiguous",null,null,null,null,null);
        var m=mechanics[0];
        return new NativePowerRule("declared",(string?)m.Attribute("activeDuration"),(string?)m.Attribute("inactiveDuration"),
            (string?)m.Attribute("maxStreakLength"),(string?)m.Attribute("consumableType"),(string?)m.Attribute("consumableQuantity"));
    }

    // The original XML declares the layout independently of the saved island.
    private static NativeMacroLayout? ReadMacroLayout(XElement item, ILookup<string,XElement> rects)
    {
        var mechanics=item.Elements("mechanics").Elements("gameEventMechanics").Elements("mechanic")
            .Where(m=>(string?)m.Attribute("type")=="macroObject" && m.Attribute("explodeToRect") is not null)
            .DistinctBy(m=>((string?)m.Attribute("explodeToRect"),(string?)m.Attribute("macroPrefix"),(string?)m.Attribute("gateName"))).ToArray();
        if(mechanics.Length!=1)return null;
        var mechanic=mechanics[0];
        var name=(string)mechanic.Attribute("explodeToRect")!;
        var matches=rects[name].ToArray();
        var gate=(string?)mechanic.Attribute("gateName");
        var prefix=(string?)mechanic.Attribute("macroPrefix");
        if(matches.Length!=1)return new NativeMacroLayout(name,prefix,gate,null,null,matches.Length==0?"missing":"ambiguous",[]);
        var rect=matches[0];
        var children=rect.Elements("objects").Elements("object").Select(o=>new NativeMacroChild(
            (string?)o.Attribute("id"),(string?)o.Attribute("itemName"),(string?)o.Attribute("x"),(string?)o.Attribute("y"),
            (string?)o.Attribute("direction"),(string?)o.Attribute("useConstructionSite"),(string?)o.Attribute("contract"))).ToArray();
        var valid=children.Length>0&&children.All(c=>!string.IsNullOrWhiteSpace(c.Id)&&!string.IsNullOrWhiteSpace(c.ItemName))
            &&children.Select(c=>c.Id).Distinct(StringComparer.Ordinal).Count()==children.Length;
        return new NativeMacroLayout(name,prefix,gate,(string?)rect.Element("width"),(string?)rect.Element("height"),valid?"declared":"invalid",children);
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
    public NativePowerRule? PowerRule { get; init; }
    public NativeMacroLayout? MacroLayout { get; init; }
    public string? CompositePreview { get; init; }
}
public sealed record NativePowerRule(string Status,string? ActiveDuration,string? InactiveDuration,string? MaxStreakLength,string? ConsumableType,string? ConsumableQuantity);
public sealed record NativeGate(string? Name,string? Type,string? Data,NativeGateKey[] Keys)
{
    public NativeGateReference[] References { get; init; } = [];
    public string? Time { get; init; }
    public string? CashCost { get; init; }
    public string? DynamicTuning { get; init; }
    public string? LoadType { get; init; }
}
public sealed record NativeGateReference(string? Name,string? Amount);
public sealed record NativeGateKey(string? Name,string? Amount,string? Viral,string? KeepOnComplete,string? RemoveAllOnComplete);
public sealed record NativeVisualGroup(string? Name,string? Direction,string? Width,string? Height,NativeVisualLayer[] Layers)
{
    public string? Phase { get; init; }
    public NativeHotspot[] Hotspots { get; init; }=[];
}
public sealed record NativeVisualLayer(string? ClassName,string? OffsetX,string? OffsetY,string? HotX,string? HotY,
    string? NumFrames,string? FrameWidth,string? FrameHeight,string[] Assets)
{
    public string? Fps { get; init; }
    public string? Type { get; init; }
    public NativeVisualAsset[] AssetRoles { get; init; }=[];
}
public sealed record NativeVisualAsset(string? Name,string Path);
public sealed record NativeHotspot(string? X,string? Y);
public sealed record NativeMacroChild(string? Id,string? ItemName,string? X,string? Y,string? Direction,string? UseConstructionSite,string? Contract);
public sealed record NativeMacroLayout(string Name,string? Prefix,string? Gate,string? Width,string? Height,string Status,NativeMacroChild[] Children);
