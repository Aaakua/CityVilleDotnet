using System.Xml;
using System.Xml.Linq;

namespace CityVilleDotnet.Common.Settings;

// Exact historical defect verified in both the quest group and the predecessor
// attribute. Do not normalize arbitrary quest graphs or change requirements.
public static class GovernorQuestCompatibility
{
    public const string Third = "q_governor_run_act2_vampire_3";
    public const string Fourth = "q_governor_run_act2_vampire_4";
    public const string Wrong = "q_governor_run_act2_student_4";
    public static byte[] Normalize(byte[] original)
    {
        using var input = new MemoryStream(original, writable:false);
        using var reader = XmlReader.Create(input,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null});
        var doc=XDocument.Load(reader,LoadOptions.PreserveWhitespace);
        var quests=doc.Root?.Elements("quest").ToArray()??[];
        var third=quests.Where(q=>(string?)q.Attribute("name")==Third).ToArray();
        var fourth=quests.Where(q=>(string?)q.Attribute("name")==Fourth).ToArray();
        if(third.Length!=1||fourth.Length!=1||(string?)fourth[0].Attribute("spawns_from")!=Third) return original;
        var edges=third[0].Elements("sequels").SelectMany(s=>s.Elements("sequel")).ToArray();
        if(edges.Length!=1||(string?)edges[0].Attribute("name")!=Wrong) return original;
        edges[0].SetAttributeValue("name",Fourth);
        using var output=new MemoryStream();
        doc.Save(output,SaveOptions.DisableFormatting);
        return output.ToArray();
    }
}
