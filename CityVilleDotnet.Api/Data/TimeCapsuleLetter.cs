using System.Security.Cryptography;
using System.Xml;
using System.Xml.Linq;

namespace CityVilleDotnet.Api.Data;

internal static class TimeCapsuleLetter
{
    private const string Printed = "assets/timecapsule/dialog_timecapsule_letter.png";
    internal const string Blank = "assets/timecapsule/dialog_timecapsule_letter_blank.png";
    private const string PrintedHash = "FCE498868386C8A2D00D6515D418B14C71A7243B7D10898D411A8C492D9A53FD";

    // QuestLetterDialog draws a localized string over the picture. Only this
    // archived background already contains the English message as pixels.
    internal static byte[] ForClient(byte[] quests, string root, ILogger log)
    {
        var source = Path.Combine(root, Printed);
        try
        {
            if (!File.Exists(source) || !File.Exists(Path.Combine(root, "local-art-v1", Blank[7..])))
                return quests;
            using var stream = File.OpenRead(source);
            if (Convert.ToHexString(SHA256.HashData(stream)) != PrintedHash ||
                !LocalArtwork.Index(root, log).ContainsKey("/" + Blank)) return quests;
            return BindBackground(quests);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.LogWarning("Time capsule background unavailable. Keeping the supplied quest artwork.");
            return quests;
        }
    }

    internal static byte[] BindBackground(byte[] quests)
    {
        using var input = new MemoryStream(quests, writable: false);
        using var reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var doc = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
        var matches = doc.Root?.Elements("quest").Where(q => (string?)q.Attribute("name") == "q_time_capsule2")
            .SelectMany(q => q.Elements("customDialogs").Elements("epilogueDialog")).ToArray();
        if (matches is not { Length: 1 } ||
            (string?)matches[0].Attribute("className") != "QuestLetterDialog" ||
            (string?)matches[0].Attribute("letterText") != "q_time_capsule2_letterText" ||
            (string?)matches[0].Attribute("imageUrl") != Printed) return quests;
        matches[0].SetAttributeValue("imageUrl", Blank);
        using var output = new MemoryStream();
        doc.Save(output, SaveOptions.DisableFormatting);
        return output.ToArray();
    }
}
