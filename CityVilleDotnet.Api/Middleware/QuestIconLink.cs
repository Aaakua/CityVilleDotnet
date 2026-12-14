using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace CityVilleDotnet.Api.Middleware;

internal sealed record QuestIconLink(string Source, bool SameChain)
{
    // Only link UI art. Never derive a new URL by changing a number.
    private static readonly Regex Stage = new(@"\A/assets/missions/([a-z0-9_]+?)([0-9]{1,3})_icon\.png\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal static Dictionary<string, QuestIconLink> Build(string root, XDocument game, XDocument quests,
        HashSet<string> map, Func<string?, string?> path)
    {
        var result = new Dictionary<string, QuestIconLink>(StringComparer.OrdinalIgnoreCase);
        var conflicts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var items = game.Root?.Elements("items").Elements("item")
            .Where(i => i.Attribute("name") != null && i.Attribute("type") != null)
            .ToLookup(i => i.Attribute("name")!.Value, StringComparer.Ordinal);
        var tasks = quests.Descendants("task").Where(t => t.Attribute("icon_url") != null)
            .GroupBy(t => (string)t.Attribute("icon_url")!, StringComparer.OrdinalIgnoreCase);
        foreach (var group in tasks)
        {
            var target = path(group.Key);
            if (target is null || !target.StartsWith("/assets/missions/", StringComparison.OrdinalIgnoreCase) ||
                map.Contains(target)) continue;
            conflicts.Add(target);
            var types = group.Select(t => (string?)t.Attribute("type")).Distinct().ToArray();
            if (types.Length != 1 || types[0] is not { Length: > 0 } type || items is null ||
                group.Any(t => (string?)t.Attribute("action") is not ("consumeItemsAtInit" or "countWorldObjectByName"
                    or "placeBuildingByName" or "harvestBusinessByName" or "harvestResidenceByName"
                    or "countConstructionOrBuildingByName" or "harvestContractByName" or "harvestPlotByName"
                    or "haveInventoryItems" or "sendTourNeighborBusinessByName" or "countCollectableByName"))) continue;
            var definitions = items[type].Take(2).ToArray();
            if (definitions.Length != 1) continue;
            var icons = definitions[0].Elements("image").Where(i => (string?)i.Attribute("name") == "icon")
                .SelectMany(i => i.DescendantsAndSelf()).ToArray();
            if (icons.Any(i => i.Attribute("numFrames") != null || i.Attribute("frameWidth") != null ||
                i.Attribute("frameHeight") != null || (string?)i.Attribute("className") == "AnimatedBitmap")) continue;
            var sources = icons.Attributes("url").Select(a => path(a.Value)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (sources.Length == 1 && sources[0] is { } source && !map.Contains(source) &&
                !source.Equals(target, StringComparison.OrdinalIgnoreCase))
                result[target] = new(source, false);
        }

        // Require explicit sequel edges and matching icon families at every hop.
        var nodes = quests.Descendants("quest").Where(q => q.Attribute("name") != null)
            .GroupBy(q => q.Attribute("name")!.Value).Where(g => g.Count() == 1)
            .Select(g => g.Single()).Select(q => (Quest: q, Id: q.Attribute("name")!.Value,
                Path: path((string?)q.Attribute("url"))))
            .Where(n => n.Path != null && !map.Contains(n.Path) && Stage.IsMatch(n.Path))
            .ToDictionary(n => n.Id);
        var edges = nodes.Keys.ToDictionary(k => k, _ => new HashSet<string>());
        foreach (var (id, node) in nodes)
        {
            var related = node.Quest.Elements("sequels").Elements("sequel")
                .Select(s => (string?)s.Attribute("name")).Append((string?)node.Quest.Attribute("spawns_from"));
            foreach (var other in related)
            {
                if (other is null || !nodes.TryGetValue(other, out var neighbor) ||
                    !Stage.Match(node.Path!).Groups[1].Value.Equals(Stage.Match(neighbor.Path!).Groups[1].Value,
                        StringComparison.OrdinalIgnoreCase)) continue;
                edges[id].Add(other);
                edges[other].Add(id);
            }
        }

        var seen = new HashSet<string>();
        var ambiguous = nodes.Values.GroupBy(n => n.Path!, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).Select(g => g.Key);
        conflicts.UnionWith(ambiguous);
        foreach (var id in nodes.Keys)
        {
            if (!seen.Add(id) || edges[id].Count == 0) continue;
            var queue = new Queue<string>();
            var component = new List<string>();
            queue.Enqueue(id);
            while (queue.TryDequeue(out var current))
            {
                component.Add(nodes[current].Path!);
                foreach (var neighbor in edges[current])
                    if (seen.Add(neighbor)) queue.Enqueue(neighbor);
            }
            var available = component.Where(p => !conflicts.Contains(p) &&
                FallbackAssetMiddleware.FindCaseInsensitiveAsset(root, p) != null).Take(2).ToArray();
            if (available.Length != 1) continue;
            foreach (var target in component)
                if (!conflicts.Contains(target) && target != available[0])
                    result.TryAdd(target, new(available[0], true));
        }
        return result;
    }
}
