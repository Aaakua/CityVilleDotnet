using System.Collections.Concurrent;
using System.Globalization;
using System.Xml.Linq;
using CityVilleDotnet.Api.Middleware;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CityVilleDotnet.Api.Pages;

// Independent historical reference: never writes settings, changes availability or buys an item.
[Authorize]
public sealed class SeasonCatalogModel(IWebHostEnvironment environment) : PageModel
{
    public sealed record Entry(string Id, string Name, string Label, bool Documented, string? Detail, string? ImagePath);
    private static readonly ConcurrentDictionary<string, Lazy<Entry[]>> Cache = new(StringComparer.Ordinal);
    private const string NewYearDetail = "Colección de Año Nuevo 2012, documentada en diciembre de 2011. El mes de publicación no acredita el día exacto de lanzamiento.";
    private static readonly Dictionary<string, (string Month, string Detail)> Documented = new(StringComparer.Ordinal)
    {
        ["res_NYE2012_house01"] = ("dic 2011", NewYearDetail),
        ["res_NYE2012_house02"] = ("dic 2011", NewYearDetail),
        ["res_NYE2012_house05"] = ("dic 2011", NewYearDetail),
        ["bus_NYE2012_high_end_clothing_shop"] = ("dic 2011", NewYearDetail),
        ["mun_NYE2012_snowboard_course"] = ("dic 2011", NewYearDetail),
        ["deco_NYE2012_party_people"] = ("dic 2011", NewYearDetail),
        ["deco_NYE2012_couple_kissing"] = ("dic 2011", NewYearDetail),
        ["deco_mjballoon"] = ("nov 2011", "Evento de la gira Michael Jackson: The Immortal World Tour, documentado en noviembre de 2011.")
    };
    private static readonly string[] Months = ["ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sep", "oct", "nov", "dic"];
    public IReadOnlyList<Entry> Rows { get; private set; } = [];
    public string Search { get; private set; } = "";
    public int CurrentPage { get; private set; }
    public int PageCount { get; private set; }
    public int Total { get; private set; }
    private const int PageSize = 48;

    public void OnGet(string? q, int p = 1)
    {
        Search = (q ?? "").Trim();
        if (Search.Length > 100) Search = Search[..100];
        var all = Cache.GetOrAdd(environment.WebRootPath, static root => new Lazy<Entry[]>(() => Load(root))).Value;
        var filtered = all.Where(x => Search.Length == 0 || x.Id.Contains(Search, StringComparison.OrdinalIgnoreCase) ||
            x.Name.Contains(Search, StringComparison.OrdinalIgnoreCase) || x.Label.Contains(Search, StringComparison.OrdinalIgnoreCase)).ToArray();
        Total = filtered.Length;
        PageCount = Math.Max(1, (Total + PageSize - 1) / PageSize);
        CurrentPage = Math.Clamp(p, 1, PageCount);
        Rows = filtered.Skip((CurrentPage - 1) * PageSize).Take(PageSize).ToArray();
    }

    private static Entry[] Load(string root)
    {
        var doc = XDocument.Load(Path.Combine(root, "gameSettings.xml"));
        var items = doc.Root?.Element("items")?.Elements("item")
            .Where(x => x.Attribute("name") is not null)
            .GroupBy(x => (string)x.Attribute("name")!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal) ?? new Dictionary<string, XElement>(StringComparer.Ordinal);
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var filename in new[] { "es_ES.xml", "en_US.xml" })
        {
            var path = Path.Combine(root, filename);
            if (!System.IO.File.Exists(path)) continue;
            foreach (var s in XDocument.Load(path).Root?.Elements("pkg").Where(x => (string?)x.Attribute("name") == "Items")
                         .Elements("string") ?? [])
            {
                var key = (string?)s.Attribute("key");
                var value = (string?)s.Element("original");
                if (key is not null && key.EndsWith("_friendlyName", StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(value))
                    names.TryAdd(key[..^"_friendlyName".Length], value);
            }
        }

        string? Read(XElement item, string field, bool attribute = false)
        {
            var visited = new HashSet<XElement>();
            while (visited.Add(item))
            {
                var value = attribute ? (string?)item.Attribute(field) : (string?)item.Element(field);
                if (value is not null) return value;
                var parent = (string?)item.Attribute("derivesFrom");
                if (parent is null || !items.TryGetValue(parent, out var next)) break;
                item = next;
            }
            return null;
        }

        // Only use original local images from this item's XML or its declared parent.
        // Resolve the actual case on Linux and reject traversal, external URLs and symlinks.
        string? FindImage(XElement item)
        {
            var visited = new HashSet<XElement>();
            while (visited.Add(item))
            {
                foreach (var group in item.Elements("image")
                    .Where(g => (string?)g.Attribute("name") is "icon" or "initial")
                    .OrderBy(g => (string?)g.Attribute("name") == "icon" ? 0 : 1))
                {
                    foreach (var url in group.DescendantsAndSelf().Attributes("url").Select(a => a.Value))
                    {
                        var path = url.StartsWith("/assets/", StringComparison.Ordinal) ? url : "/" + url;
                        if (!path.StartsWith("/assets/", StringComparison.Ordinal) ||
                            path.Contains('%') || path.Contains('?') || path.Contains('#') ||
                            Path.GetExtension(path).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg" or ".gif"))
                            continue;
                        var file = FallbackAssetMiddleware.FindCaseInsensitiveAsset(root, path);
                        if (file is null) continue;
                        var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
                        return "/" + string.Join("/", relative.Split('/').Select(Uri.EscapeDataString));
                    }
                }
                var parent = (string?)item.Attribute("derivesFrom");
                if (parent is null || !items.TryGetValue(parent, out var next)) break;
                item = next;
            }
            return null;
        }

        static DateOnly? ParseDate(string? value)
        {
            var token = value?.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            return DateOnly.TryParseExact(token, ["M/d/yyyy", "MM/dd/yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
        }

        var entries = new List<Entry>();
        foreach (var (id, item) in items)
        {
            var name = names.GetValueOrDefault(id, id);
            if (Documented.TryGetValue(id, out var known))
            {
                entries.Add(new Entry(id, name, "Objeto de colección · " + known.Month, true, known.Detail, FindImage(item)));
                continue;
            }
            if (!string.Equals(Read(item, "buyable", true), "true", StringComparison.OrdinalIgnoreCase)) continue;
            var start = ParseDate(Read(item, "startDate"));
            var end = ParseDate(Read(item, "endDate"));
            if (end is null) continue;
            // Repeated September 2011 default and long-dated expiry are not release evidence.
            if (start is not null && end < start)
                entries.Add(new Entry(id, name, "Objeto con fecha por revisar", false, "El XML contiene una fecha final anterior al inicio.", FindImage(item)));
            else if (start is not null && start.Value != new DateOnly(2011, 9, 14) &&
                     start.Value.Year is >= 2010 and <= 2013 && end.Value.Year <= 2014 &&
                     end.Value.DayNumber - start.Value.DayNumber <= 366)
                entries.Add(new Entry(id, name, $"Objeto de temporada · {Months[start.Value.Month - 1]} {start.Value.Year} (inicio XML)", false, "Fecha técnica, no lanzamiento histórico confirmado.", FindImage(item)));
            else if (end.Value.Year <= 2014)
                entries.Add(new Entry(id, name, "Objeto de temporada · fecha por verificar", false, "No existe evidencia fiable del mes original.", FindImage(item)));
        }
        return entries.OrderByDescending(x => x.Documented).ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
