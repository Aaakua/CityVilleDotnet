using Microsoft.AspNetCore.StaticFiles;

namespace CityVilleDotnet.Api.Middleware;

// The legacy archive can contain FLV/F4V alongside modern containers.
// Serving the bytes does not imply that a given Flash emulator can decode them.
public static class LegacyVideoAssets
{
    private static readonly Dictionary<string,string> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        [".flv"]="video/x-flv",
        [".f4v"]="video/mp4",
        [".mp4"]="video/mp4",
        [".m4v"]="video/mp4",
        [".webm"]="video/webm",
        [".mov"]="video/quicktime",
        [".ogv"]="video/ogg"
    };

    public static string? GetContentType(string path) => Types.GetValueOrDefault(Path.GetExtension(path));

    public static FileExtensionContentTypeProvider CreateContentTypeProvider()
    {
        var provider = new FileExtensionContentTypeProvider();
        foreach (var entry in Types) provider.Mappings[entry.Key]=entry.Value;
        return provider;
    }
}
