using CityVilleDotnet.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using System.Security.Cryptography;

namespace CityVilleDotnet.Test.Integration;

public sealed class InstalledAssetIndexTests
{
    [Theory]
    [InlineData("/assets/item.png", true, true)]
    [InlineData("/assets//item.png", true, true)]
    [InlineData("/assets/item.png", false, false)]
    [InlineData("/assets/other.png", true, false)]
    public async Task LabelsOnlyAnExactInstalledCopy(string url, bool same, bool expected)
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var payload = new byte[] { 1, 2, 3 };
            var sha = Convert.ToHexString(SHA256.HashData(payload));
            File.WriteAllText(Path.Combine(dir.FullName, "lab-assets.manifest"),
                $"assets/item.png\tgenerated-local\t{sha}\nassets/other.png\tbad header\t{sha}\n");
            File.WriteAllBytes(Path.Combine(dir.FullName, "item.png"), same ? payload : new byte[] { 1, 2, 4 });
            using var provider = new PhysicalFileProvider(dir.FullName);
            var ctx = new DefaultHttpContext();
            ctx.Request.Path = url;
            var index = new InstalledAssetIndex(dir.FullName);
            Assert.Equal(expected, index.IsInstalledCopy(url.Replace("//", "/").TrimStart('/'), Path.Combine(dir.FullName, "item.png")));
            await index.PrepareAsync(
                new StaticFileResponseContext(ctx, provider.GetFileInfo("item.png")));
            Assert.Equal(expected, ctx.Response.Headers.ContainsKey("X-CityVille-Asset"));
            Assert.Equal(expected ? "no-store" : "public, max-age=2592000", ctx.Response.Headers.CacheControl.ToString());
        }
        finally { dir.Delete(true); }
    }
}