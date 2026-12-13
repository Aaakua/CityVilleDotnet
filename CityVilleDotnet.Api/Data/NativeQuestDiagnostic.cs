using CityVilleDotnet.Common.Settings.QuestSettings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Api.Data;

// Read-only view of direct definitions and saved rows; no eligibility inference.
public sealed record NativeQuestTaskDiagnostic(string Action,string? Type,string Total,int? Progress,int? Purchased,
    int? Streak,bool InvalidCounters);
public sealed record NativeQuestDiagnostic(string Name,string Status,int RowCount,string? SpawnsFrom,string? Visible,
    string? Validate,int? RequiredLevel,int? RequiredPopulation,string[] Experiments,
    NativeQuestTaskDiagnostic[] Tasks,string[] Sequels,string[] MissingSequels,
    string[] AmbiguousSequels,string? ParentStatus,bool CounterLengthMismatch,string Category)
{
    private static readonly string[] CampaignTerms = ["governor","vampir","dracula","bella","liberty","theater","theatre","amphitheat","performance","concert","salvador"];
    private static readonly string[] PowerTerms = ["qf_dam_","q_dam_it","electric_company","windfarm","solar_power_plant","waterfall_pow","mun_dam","mun_electricco","pow_windmill"];
    private static readonly string[] MacroTerms = ["island_ferry","macro_keys_dubai","key_dubai","whale_rescue","glassfactory","glass_factory","q_factory_municipal","q_factory_business","q_factory_residence","roadside_attract","equality"];
    private static bool Matches(string? value,string[] terms) => value is not null && terms.Any(t => value.Contains(t,StringComparison.OrdinalIgnoreCase));
    private static string? CategoryOf(string name,IEnumerable<QuestItem> definitions)
    {
        if(Matches(name,PowerTerms)||definitions.Any(d=>d.Tasks.Tasks.Any(t=>t.Action is "haveEnergyBonus" or "checkStreakEffect" or "countNumAtThisStreak" || Matches(t.Type,PowerTerms))))return "power";
        if(Matches(name,MacroTerms)||definitions.Any(d=>d.Tasks.Tasks.Any(t=>Matches(t.Type,MacroTerms))))return "special-buildings";
        if(Matches(name,CampaignTerms)||definitions.Any(d=>d.Tasks.Tasks.Any(t=>Matches(t.Type,CampaignTerms))))return "campaign-theater";
        return null;
    }
    public static NativeQuestDiagnostic[] From(IEnumerable<QuestItem> definitions,IEnumerable<Quest> saved)
    {
        var lookup=definitions.ToLookup(q=>q.Name,StringComparer.Ordinal);
        var rows=saved.ToLookup(q=>q.Name,StringComparer.Ordinal);
        var names=lookup.Select(g=>g.Key).Concat(rows.Select(g=>g.Key)).Distinct(StringComparer.Ordinal)
            .Select(n=>(Name:n,Category:CategoryOf(n,lookup[n])))
            .Where(x=>x.Category is not null)
            // Retain active saved critical quests before merely declared definitions.
            .OrderByDescending(x=>rows[x.Name].Any(q=>q.QuestType==QuestType.Active))
            .ThenByDescending(x=>rows.Contains(x.Name))
            .ThenBy(x=>x.Category=="power"?0:x.Category=="special-buildings"?1:2)
            .ThenBy(x=>x.Name,StringComparer.Ordinal).Take(256);
        return names.Select(entry=>{
            var name=entry.Name;
            var defs=lookup[name].ToArray();
            var persisted=rows[name].ToArray();
            var definition=defs.Length==1?defs[0]:null;
            var row=persisted.Length==1?persisted[0]:null;
            var status=defs.Length>1||persisted.Length>1?"ambiguous":definition is null?"missing-definition":row is null?"not-started":row.QuestType.ToString();
            var tasks=definition?.Tasks.Tasks.Select((t,i)=>{
                int? progress=row is not null&&i<row.Progress.Length?row.Progress[i]:null;
                int? purchased=row is not null&&i<row.Purchased.Length?row.Purchased[i]:null;
                var invalid=progress is <0||purchased is <0||!int.TryParse(t.Total,out var required)||required<0;
                return new NativeQuestTaskDiagnostic(t.Action,t.Type,t.Total,progress,purchased,t.Streak,invalid);
            }).ToArray()??[];
            var sequels=definition?.Sequels?.Sequels?.Select(s=>s.Name).ToArray()??[];
            var parent=definition?.SpawnsFrom;
            string? parentStatus=null;
            if(!string.IsNullOrWhiteSpace(parent)&&parent!="noparent"&&!parent.StartsWith("_",StringComparison.Ordinal)){
                var parentDefinitions=lookup[parent].Count();var parentRows=rows[parent].ToArray();
                parentStatus=parentDefinitions>1||parentRows.Length>1?"ambiguous":parentDefinitions==0?"missing-definition":parentRows.Length==0?"not-started":parentRows[0].QuestType.ToString();
            }
            return new NativeQuestDiagnostic(name,status,persisted.Length,parent,definition?.Visible,
                definition?.Validate,definition?.RequiredLevel,definition?.RequiredPopulation,
                definition?.Experiments?.Select(e=>e.Name??"").ToArray()??[],tasks,sequels,
                sequels.Where(s=>!lookup.Contains(s)).ToArray(),
                sequels.Where(s=>lookup[s].Skip(1).Any()).ToArray(),parentStatus,
                row is not null&&definition is not null&&(row.Progress.Length!=tasks.Length||row.Purchased.Length!=tasks.Length),entry.Category!);
        }).ToArray();
    }
}
