using System.Security.Cryptography;

namespace CityVilleDotnet.Api.Data;

// One generated visual configuration per server process. URL and response use the same bytes.
public sealed class CompatibleSettingsSnapshot
{
    private readonly byte[] _bytes;
    public string Version { get; }

    public CompatibleSettingsSnapshot(byte[] bytes)
    {
        _bytes = (byte[])bytes.Clone();
        Version = Convert.ToHexString(SHA256.HashData(_bytes)).ToLowerInvariant();
    }

    public string Url(HttpRequest request) =>
        $"{request.Scheme}://{request.Host}{request.PathBase}/gameSettings.compat.xml?v={Version}";

    public IResult Response(HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        return Results.File(_bytes, "application/xml");
    }
}
