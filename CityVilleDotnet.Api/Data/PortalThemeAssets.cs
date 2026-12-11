namespace CityVilleDotnet.Api.Data;

// The game archive is mounted at wwwroot. It must not shadow frontend code shipped with the API.
internal static class PortalThemeAssets
{
    private static byte[] Read(string resource)
    {
        using var stream = typeof(PortalThemeAssets).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException("Missing embedded portal asset: " + resource);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static readonly Lazy<byte[]> Script = new(() => Read("CityVille.Portal.Theme.js"));
    private static readonly Lazy<byte[]> Styles = new(() => Read("CityVille.Portal.Theme.css"));

    internal static async Task<bool> TryRespondAsync(HttpContext context)
    {
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
            return false;
        var (payload, contentType) = context.Request.Path.Value switch
        {
            "/js/portal-theme.js" => (Script.Value, "text/javascript; charset=utf-8"),
            "/css/portal-theme.css" => (Styles.Value, "text/css; charset=utf-8"),
            _ => ((byte[]?)null, "")
        };
        if (payload is null) return false;
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = contentType;
        context.Response.ContentLength = payload.Length;
        context.Response.Headers.CacheControl = "no-store";
        if (!HttpMethods.IsHead(context.Request.Method))
            await context.Response.Body.WriteAsync(payload, context.RequestAborted);
        return true;
    }
}
