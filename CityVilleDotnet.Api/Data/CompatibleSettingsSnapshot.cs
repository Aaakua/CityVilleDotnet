using System.Security.Cryptography;
using System.Xml.Linq;

namespace CityVilleDotnet.Api.Data;

// One generated visual configuration per server process. URL and response use the same bytes.
public sealed class CompatibleSettingsSnapshot
{
    private readonly byte[] _bytes;
    private readonly Lazy<CompatibleSettingsSnapshot?> _introWildernessProbe;
    public CompatibleSettingsSnapshot? IntroWildernessProbe => _introWildernessProbe.Value;
    public string Version { get; }
    public Lazy<NativeVisualCatalog> NativeVisuals { get; }
    public Lazy<NativeGovernorSagaCatalog?> GovernorSaga { get; }

    public CompatibleSettingsSnapshot(byte[] bytes)
    {
        _bytes = (byte[])bytes.Clone();
        NativeVisuals = new(() => NativeVisualCatalog.Read(_bytes));
        GovernorSaga = new(() => NativeGovernorSagaCatalog.Read(_bytes));
        Version = Convert.ToHexString(SHA256.HashData(_bytes)).ToLowerInvariant();
        _introWildernessProbe = new(() => BuildIntroWildernessProbe(_bytes) is { } probe
            ? new CompatibleSettingsSnapshot(probe) : null);
    }

    public string Url(HttpRequest request) =>
        $"{request.Scheme}://{request.Host}{request.PathBase}/gameSettings.compat.xml?v={Version}";

    public string IntroWildernessProbeUrl(HttpRequest request) =>
        IntroWildernessProbe is { } probe
            ? $"{request.Scheme}://{request.Host}{request.PathBase}/gameSettings.lab-wilderness.xml?v={probe.Version}"
            : Url(request);

    // Diagnostic only: retain the native tutorial and its Welcome action.
    // Do not change other guides, world data, the original snapshot, or saved player state.
    internal static byte[]? BuildIntroWildernessProbe(byte[] bytes)
    {
        using var source = new MemoryStream(bytes, writable: false);
        var doc = XDocument.Load(source, LoadOptions.PreserveWhitespace);
        var guides = doc.Root?.Element("guides")?.Elements("guide")
            .Where(g => (string?)g.Attribute("name") == "Intro" &&
                        (string?)g.Attribute("trigger") == "NewUser").ToArray();
        if (guides is not { Length: 1 }) return null;
        var actions = guides[0].Elements("action").ToArray();
        var waits = actions.Where(a => (string?)a.Attribute("name") == "WaitForWilderness").ToArray();
        if (waits.Length != 1 || (string?)waits[0].Attribute("percent") != "50") return null;
        var index = Array.IndexOf(actions, waits[0]);
        if (index < 2 || index + 1 >= actions.Length ||
            (string?)actions[index - 1].Attribute("name") != "DisplayMask" ||
            !actions.Take(index).Any(a => (string?)a.Attribute("name") == "TutorialStart") ||
            (string?)actions[index + 1].Attribute("name") != "Notify" ||
            (string?)actions[index + 1].Element("notify")?.Attribute("name") != "Welcome")
            return null;
        waits[0].Remove();
        using var output = new MemoryStream();
        doc.Save(output, SaveOptions.DisableFormatting);
        return output.ToArray();
    }

    public IResult Response(HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        return Results.File(_bytes, "application/xml");
    }
}
