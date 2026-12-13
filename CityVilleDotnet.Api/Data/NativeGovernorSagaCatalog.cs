using System.Xml.Linq;
using CityVilleDotnet.Common.Settings.QuestSettings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Api.Data;

public sealed record NativeCampaignReward(string Type,string Value);
public sealed record NativeCampaignQuest(string Name,string Status,string? Parent,string[] Sequels,string? ExpectedNext,bool LinkMismatch,string? ExpectedPrevious,bool ParentMismatch,string? NextStatus,
    string[] MissingLinks,string[] AmbiguousLinks,bool DuplicateLinks,bool SelfLink,bool RepeatedAcrossGroups);
public sealed record NativeCampaignGroup(string Name,string Status,NativeCampaignQuest[] Quests,int Completed,string? FirstUnresolved,int CompletedAfterGap);
public sealed record NativeCampaignAct(string Name,NativeCampaignReward[] Rewards,NativeCampaignGroup[] Groups);
public sealed record NativeCampaign(string Name,NativeCampaignReward[] Rewards,NativeCampaignAct[] Acts);

public sealed class NativeGovernorSagaCatalog
{
    private sealed record Group(string Name,string Status,string[] Quests);
    private sealed record Act(string Name,NativeCampaignReward[] Rewards,Group[] Groups);
    private readonly NativeCampaignReward[] rewards;
    private readonly Act[] acts;
    private NativeGovernorSagaCatalog(NativeCampaignReward[] rewards,Act[] acts)
    { this.rewards=rewards;this.acts=acts; }
    private static NativeCampaignReward[] Rewards(XElement e)=>e.Elements("rewards").Elements("reward")
        .Where(r=>r.Attribute("type") is not null&&r.Attribute("value") is not null)
        .Select(r=>new NativeCampaignReward((string)r.Attribute("type")!,(string)r.Attribute("value")!)).ToArray();
    public static NativeGovernorSagaCatalog? Read(byte[] bytes)
    {
        using var stream=new MemoryStream(bytes,writable:false);
        var doc=XDocument.Load(stream);
        var saga=doc.Root?.Element("sagas")?.Elements("saga").Where(s=>(string?)s.Attribute("name")=="GovernorSaga").ToArray();
        if(saga is not {Length:1})return null;
        var lookup=(doc.Root?.Element("questGroups")?.Elements("questGroup")??[])
            .Where(g=>g.Attribute("name") is not null).ToLookup(g=>(string)g.Attribute("name")!,StringComparer.Ordinal);
        var acts=saga[0].Elements("act").Select(a=>new Act((string?)a.Attribute("name")??"",Rewards(a),
            a.Elements("questGroup").Select(r=>{
                var name=(string?)r.Attribute("name")??"";
                var defs=lookup[name].ToArray();
                if(defs.Length!=1)return new Group(name,defs.Length==0?"missing-group":"ambiguous-group",[]);
                var quests=defs[0].Elements("quest").Select(q=>q.Value.Trim()).ToArray();
                if(quests.Length==0||quests.Any(string.IsNullOrWhiteSpace)||quests.Distinct(StringComparer.Ordinal).Count()!=quests.Length)
                    return new Group(name,"invalid-group",[]);
                return new Group(name,"declared",quests);
            }).ToArray())).ToArray();
        return new NativeGovernorSagaCatalog(Rewards(saga[0]),acts);
    }
    public NativeCampaign Inspect(IEnumerable<QuestItem> definitions,IEnumerable<Quest> saved)
    {
        var defs=definitions.ToLookup(q=>q.Name,StringComparer.Ordinal);
        var rows=saved.ToLookup(q=>q.Name,StringComparer.Ordinal);
        var membership=acts.SelectMany(a=>a.Groups).SelectMany(g=>g.Quests).ToLookup(n=>n,StringComparer.Ordinal);
        string Status(string name)
        {
            var count=defs[name].Count();var persisted=rows[name].ToArray();
            return count>1||persisted.Length>1?"ambiguous":count==0?"missing-definition":persisted.Length==0?"not-started":persisted[0].QuestType.ToString();
        }
        return new NativeCampaign("GovernorSaga",rewards,acts.Select(a=>new NativeCampaignAct(a.Name,a.Rewards,a.Groups.Select(g=>{
            var quests=g.Quests.Select((name,i)=>{
                var d=defs[name].ToArray();
                var definition=d.Length==1?d[0]:null;
                var status=Status(name);
                var links=definition?.Sequels?.Sequels?.Select(s=>s.Name).ToArray()??[];
                var expected=i+1<g.Quests.Length?g.Quests[i+1]:null;
                var previous=i>0?g.Quests[i-1]:null;
                return new NativeCampaignQuest(name,status,definition?.SpawnsFrom,links,expected,expected is not null&&!links.Contains(expected,StringComparer.Ordinal),
                    previous,definition is not null&&previous is not null&&definition.SpawnsFrom!=previous,
                    expected is null?null:Status(expected),links.Where(n=>!defs.Contains(n)).Distinct(StringComparer.Ordinal).ToArray(),
                    links.Where(n=>defs[n].Skip(1).Any()).Distinct(StringComparer.Ordinal).ToArray(),
                    links.Distinct(StringComparer.Ordinal).Count()!=links.Length,links.Contains(name,StringComparer.Ordinal),membership[name].Skip(1).Any());
            }).ToArray();
            var first=Array.FindIndex(quests,q=>q.Status!=nameof(QuestType.Completed));
            return new NativeCampaignGroup(g.Name,g.Status,quests,quests.Count(q=>q.Status==nameof(QuestType.Completed)),
                first<0?null:quests[first].Name,first<0?0:quests.Skip(first+1).Count(q=>q.Status==nameof(QuestType.Completed)));
        }).ToArray())).ToArray());
    }
}
