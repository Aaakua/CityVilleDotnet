using System.Collections.Concurrent;
using System.Globalization;
using System.Xml.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CityVilleDotnet.Api.Pages;

// Independent historical reference: never writes settings, changes availability or buys an item.
[Authorize]
public sealed class SeasonCatalogModel(IWebHostEnvironment environment) : PageModel
{
    public sealed record Entry(string Id, string Name, string Label, string? Source, string? Detail);
    private static readonly ConcurrentDictionary<string, Lazy<Entry[]>> Cache = new(StringComparer.Ordinal);
    private const string NewYearSource = "https://fans-cityville-vip.blogspot.com/2011/12/";
    private static readonly Dictionary<string, (string Month, string Source)> Documented = new(StringComparer.Ordinal)
    {
        ["res_NYE2012_house01"] = ("dic 2011", NewYearSource),
        ["res_NYE2012_house02"] = ("dic 2011", NewYearSource),
        ["res_NYE2012_house05"] = ("dic 2011", NewYearSource),
        ["bus_NYE2012_high_end_clothing_shop"] = ("dic 2011", NewYearSource),
        ["mun_NYE2012_snowboard_course"] = ("dic 2011", NewYearSource),
        ["deco_NYE2012_party_people"] = ("dic 2011", NewYearSource),
        ["deco_NYE2012_couple_kissing"] = ("dic 2011", NewYearSource),
        ["deco_mjballoon"] = ("nov 2011", "https://zynga-blog.blogspot.com/2011/11/guide-to-mjs-immortal-tour.html?m=0")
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
                entries.Add(new Entry(id, name, "Objeto de colección · " + known.Month, known.Source, "Colección documentada en una publicación de la época."));
                continue;
            }
            if (!string.Equals(Read(item, "buyable", true), "true", StringComparison.OrdinalIgnoreCase)) continue;
            var start = ParseDate(Read(item, "startDate"));
            var end = ParseDate(Read(item, "endDate"));
            if (end is null) continue;
            // Repeated September 2011 default and long-dated expiry are not release evidence.
            if (start is not null && end < start)
                entries.Add(new Entry(id, name, "Objeto con fecha por revisar", null, "El XML contiene una fecha final anterior al inicio."));
            else if (start is not null && start.Value != new DateOnly(2011, 9, 14) &&
                     start.Value.Year is >= 2010 and <= 2013 && end.Value.Year <= 2014 &&
                     end.Value.DayNumber - start.Value.DayNumber <= 366)
                entries.Add(new Entry(id, name, $"Objeto de temporada · {Months[start.Value.Month - 1]} {start.Value.Year} (inicio XML)", null, "Fecha técnica, no lanzamiento histórico confirmado."));
            else if (end.Value.Year <= 2014)
                entries.Add(new Entry(id, name, "Objeto de temporada · fecha por verificar", null, "No existe evidencia fiable del mes original."));
        }
        return entries.OrderByDescending(x => x.Source is not null).ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
