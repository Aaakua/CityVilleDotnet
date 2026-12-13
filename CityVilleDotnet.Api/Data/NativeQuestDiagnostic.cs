using CityVilleDotnet.Common.Settings.QuestSettings;
using CityVilleDotnet.Domain.Entities;

namespace CityVilleDotnet.Api.Data;

// Read-only view of direct definitions and saved rows; no eligibility inference.
public sealed record NativeQuestTaskDiagnostic(string Action,string? Type,string Total,int? Progress,int? Purchased);
public sealed record NativeQuestDiagnostic(string Name,string Status,int RowCount,string? SpawnsFrom,string? Visible,
    string? Validate,int? RequiredLevel,int? RequiredPopulation,string[] Experiments,
    NativeQuestTaskDiagnostic[] Tasks,string[] Sequels,string[] MissingSequels)
{
    private static readonly string[] Terms = ["governor","vampir","dracula","bella","liberty","theater","theatre","amphitheat","performance","concert","salvador"];
    private static bool Matches(string? value) => value is not null && Terms.Any(t => value.Contains(t,StringComparison.OrdinalIgnoreCase));

    public static NativeQuestDiagnostic[] From(IEnumerable<QuestItem> definitions,IEnumerable<Quest> saved)
    {
        var lookup=definitions.ToLookup(q=>q.Name,StringComparer.Ordinal);
        var rows=saved.ToLookup(q=>q.Name,StringComparer.Ordinal);
        var names=lookup.Where(g=>g.Any(d=>Matches(d.Name)||d.Tasks.Tasks.Any(t=>Matches(t.Type))))
            .Select(g=>g.Key).Concat(rows.Where(g=>Matches(g.Key)).Select(g=>g.Key))
            .Distinct(StringComparer.Ordinal).OrderBy(n=>n,StringComparer.Ordinal).Take(256);
        return names.Select(name=>{
            var defs=lookup[name].ToArray();
            var persisted=rows[name].ToArray();
            var definition=defs.Length==1?defs[0]:null;
            var row=persisted.Length==1?persisted[0]:null;
            var status=defs.Length>1||persisted.Length>1?"ambiguous":definition is null?"missing-definition":row is null?"not-started":row.QuestType.ToString();
            var tasks=definition?.Tasks.Tasks.Select((t,i)=>new NativeQuestTaskDiagnostic(t.Action,t.Type,t.Total,
                row is not null&&i<row.Progress.Length?row.Progress[i]:null,
                row is not null&&i<row.Purchased.Length?row.Purchased[i]:null)).ToArray()??[];
            var sequels=definition?.Sequels?.Sequels?.Select(s=>s.Name).ToArray()??[];
            return new NativeQuestDiagnostic(name,status,persisted.Length,definition?.SpawnsFrom,definition?.Visible,
                definition?.Validate,definition?.RequiredLevel,definition?.RequiredPopulation,
                definition?.Experiments?.Select(e=>e.Name??"").ToArray()??[],tasks,sequels,
                sequels.Where(s=>!lookup.Contains(s)).ToArray());
        }).ToArray();
    }
}
