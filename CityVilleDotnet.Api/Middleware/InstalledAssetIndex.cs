using Microsoft.AspNetCore.StaticFiles;
using System.Security.Cryptography;

namespace CityVilleDotnet.Api.Middleware;

// The optional, local-only index labels copies installed alongside original assets.
// It never supplies file paths for serving, and a changed file is treated as original.
internal sealed class InstalledAssetIndex
{
    private readonly Dictionary<string, (string Kind, string Sha)> entries =
        new(StringComparer.OrdinalIgnoreCase);

    public InstalledAssetIndex(string root)
    {
        var file = Path.Combine(root, "lab-assets.manifest");
        if (!File.Exists(file)) return;
        foreach (var line in File.ReadLines(file))
        {
            var fields = line.Split('\t');
            if (fields.Length != 3 || !fields[0].StartsWith("assets/", StringComparison.Ordinal)
                || fields[1].Length is < 1 or > 64
                || fields[1].Any(c => !(char.IsAsciiLetterOrDigit(c) || c == '-'))
                || fields[2].Length != 64 || !fields[2].All(Uri.IsHexDigit)) continue;
            entries["/" + fields[0]] = (fields[1], fields[2]);
        }
    }

    // Only called with paths enumerated locally, never paths supplied by a manifest.
    public bool IsInstalledCopy(string relative, string file)
    {
        if (!entries.TryGetValue("/" + relative, out var entry)) return false;
        using var data = File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(data)).Equals(entry.Sha, StringComparison.OrdinalIgnoreCase);
    }

    public async Task PrepareAsync(StaticFileResponseContext ctx)
    {
        if (!ctx.Context.Request.Path.StartsWithSegments("/assets")) return;
        var headers = ctx.Context.Response.Headers;
        headers.CacheControl = "public, max-age=2592000";
        var path = ctx.Context.Request.Path.Value!.Replace("//", "/");
        if (!entries.TryGetValue(path, out var entry)) return;
        await using var data = ctx.File.CreateReadStream();
        var digest = await SHA256.HashDataAsync(data, ctx.Context.RequestAborted);
        if (!Convert.ToHexString(digest).Equals(entry.Sha, StringComparison.OrdinalIgnoreCase)) return;
        headers.CacheControl = "no-store";
        headers["X-CityVille-Asset"] = entry.Kind;
    }
}