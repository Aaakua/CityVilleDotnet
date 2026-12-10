using System.Collections.Concurrent;
using System.Buffers.Binary;
using System.Text.RegularExpressions;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Common.Settings;
using SkiaSharp;

namespace CityVilleDotnet.Api.Middleware;

public class FallbackAssetMiddleware(
    RequestDelegate next,
    IWebHostEnvironment env,
    IConfiguration configuration,
    ILogger<FallbackAssetMiddleware> logger)
{
    private readonly Dictionary<string, string> _fallbacks = new(configuration.GetSection("assetFallbacks").Get<Dictionary<string, string>>() ?? [], StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<(string File, int Height), byte[]> _resizedPlaceholders = new();
    private readonly ConcurrentDictionary<string, byte[]> _resizedViralIcons = new(StringComparer.Ordinal);

    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);

        if (!context.Response.HasStarted && context.Response.StatusCode == 404 &&
            (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method)) &&
            context.Request.Path.StartsWithSegments("/assets"))
        {
            var requestPath = context.Request.Path.Value!;
            var logPath = requestPath.Sanitize();
            var extension = Path.GetExtension(logPath).ToLowerInvariant();
            var contentType = extension switch
            {
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                ".mp3" => "audio/mpeg",
                ".swf" => "application/x-shockwave-flash",
                ".css" => "text/css",
                _ => null
            };

            if (contentType != null)
            {
                // Linux is case-sensitive; historical asset archives sometimes are not.
                var recoveredFile = FindCaseInsensitiveAsset(env.WebRootPath, requestPath);
                if (recoveredFile is not null)
                {
                    logger.LogDebug("Recovered asset with different casing: {RequestPath}", logPath);
                    context.Response.Headers["X-CityVille-Asset"] = "case-recovered";
                    await SendFallbackAsync(context, recoveredFile, contentType);
                    return;
                }

                var fallbackFile = GetConfiguredFallback(requestPath, logPath);

                if (fallbackFile is not null)
                {
                    logger.LogWarning("Asset not found: {RequestPath}, serving configured fallback: {FallbackFile}", logPath, fallbackFile);

                    context.Response.Headers["X-CityVille-Asset"] = "configured-fallback";
                    await SendFallbackAsync(context, fallbackFile, contentType);
                    return;
                }

                if (await TryRecoverViralIconAsync(context, requestPath)) return;

                // Preserve the complete filename and object folder. Only known historical directory
                // moves or a non-seasonal equivalent of a winter image are accepted.
                var relocated = FindKnownFolderAlias(env.WebRootPath, requestPath);
                if (relocated is not null)
                {
                    logger.LogDebug("Recovered original named image via folder alias: {RequestPath}", logPath);
                    context.Response.Headers["X-CityVille-Asset"] = "folder-alias";
                    await SendFallbackAsync(context, relocated, contentType);
                    return;
                }

                // Same object and same construction stage, only the directional token may change.
                var alternateAngle = FindAlternateAngle(env.WebRootPath, requestPath);
                if (alternateAngle is not null)
                {
                    context.Response.Headers["X-CityVille-Asset"] = "alternate-angle";
                    logger.LogDebug("Recovered missing orientation {Path} with {Angle}", logPath, alternateAngle);
                    await SendFallbackAsync(context, alternateAngle, contentType);
                    return;
                }

                var placeholder = GameSettingsManager.Instance.GetAssetPlaceholder(requestPath);
                var placeholderFile = placeholder is not null ? ResolveFallbackFile(logPath, placeholder.Path) : null;

                if (placeholder is not null && placeholderFile is not null)
                {
                    logger.LogWarning("Asset not found: {RequestPath}, serving construction placeholder: {PlaceholderFile}", logPath, placeholderFile);

                    context.Response.Headers["X-CityVille-Asset"] = "construction-placeholder";
                    if (placeholder.Height is null)
                    {
                        await SendFallbackAsync(context, placeholderFile, contentType);
                    }
                    else
                    {
                        try
                        {
                            var key = (placeholderFile, placeholder.Height.Value);
                            var image = _resizedPlaceholders.Count < 256
                                ? _resizedPlaceholders.GetOrAdd(key, x => RenderPlaceholder(x.File, x.Height))
                                : RenderPlaceholder(key.Item1, key.Item2);
                            SetFallbackHeaders(context, "image/png");
                            context.Response.ContentLength = image.Length;
                            if (!HttpMethods.IsHead(context.Request.Method))
                                await context.Response.Body.WriteAsync(image);
                        }
                        catch (Exception ex) when (!context.Response.HasStarted && ex is not OperationCanceledException)
                        {
                            logger.LogWarning(ex, "Unable to resize construction placeholder {Path}", logPath);
                            await SendFallbackAsync(context, placeholderFile, "image/png");
                        }
                    }

                    return;
                }

                var defaultFile = Path.Combine(env.WebRootPath, "assets", $"default{extension}");

                if (File.Exists(defaultFile))
                {
                    logger.LogWarning("Asset not found: {RequestPath}, serving default fallback: {DefaultFile}", logPath, defaultFile);

                    context.Response.Headers["X-CityVille-Asset"] = "default-fallback";
                    await SendFallbackAsync(context, defaultFile, contentType);
                }
                else
                {
                    context.Response.Headers["X-CityVille-Asset"] = "missing";
                    context.Response.Headers.CacheControl = "no-store";
                    logger.LogWarning("Asset not found: {RequestPath}, but no default fallback exists at: {DefaultFile}", logPath, defaultFile);
                }
            }
        }
    }

    internal static string? FindAlternateAngle(string webRoot, string requestPath)
    {
        if (Path.GetExtension(requestPath).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg" or ".gif")) return null;
        var slash = requestPath.LastIndexOf('/');
        if (slash < 0) return null;
        var name = requestPath[(slash+1)..];
        // Atlases must be repaired together with their frame metadata, not redirected here.
        if (Regex.IsMatch(name, @"_\d+x\d+\.png$", RegexOptions.IgnoreCase)) return null;
        var matches = Regex.Matches(name, @"(?<![A-Za-z0-9])(NE|NW|SE|SW|N|S|E|W)(?![A-Za-z0-9])", RegexOptions.IgnoreCase);
        if (matches.Count != 1) return null;
        var match = matches[0];
        foreach (var angle in new[] { "SE", "SW", "NE", "NW", "S", "N", "E", "W" })
        {
            if (angle.Equals(match.Value, StringComparison.OrdinalIgnoreCase)) continue;
            var path = requestPath[..(slash+1)] + name[..match.Index] + angle + name[(match.Index+match.Length)..];
            var candidate = FindCaseInsensitiveAsset(webRoot, path);
            if (candidate is not null) return candidate;
        }
        return null;
    }

    internal static string? FindKnownFolderAlias(string webRoot, string requestPath)
    {
        var extension = Path.GetExtension(requestPath).ToLowerInvariant();
        if (extension is not (".png" or ".jpg" or ".jpeg" or ".gif")) return null;
        (string From, string To)[] rules = [
            ("/assets/winter/", "/assets/"),
            ("/assets/npcs/", "/assets/NPC/"),
            ("/assets/wonders/", "/assets/landmarks/"),
            ("/assets/holiday/LakeHoliday/", "/assets/decorations/"),
            ("/assets/airportUpgrades/content/", "/assets/municipals/")
        ];
        foreach (var (from, to) in rules)
        {
            if (!requestPath.StartsWith(from, StringComparison.OrdinalIgnoreCase)) continue;
            var recovered = FindCaseInsensitiveAsset(webRoot, to + requestPath[from.Length..]);
            if (recovered is not null) return recovered;
        }
        return null;
    }

    internal static string? FindCaseInsensitiveAsset(string webRoot, string requestPath)
    {
        var parts = requestPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || !parts[0].Equals("assets", StringComparison.OrdinalIgnoreCase) ||
            parts.Any(p => p is "." or ".." || p.Contains('\\') || p.Contains(':') || p.Contains('\0')))
            return null;

        try
        {
            var current = Path.GetFullPath(webRoot);
            foreach (var part in parts)
            {
                if (!Directory.Exists(current)) return null;
                var exact = Path.Combine(current, part);
                if (File.Exists(exact) || Directory.Exists(exact))
                {
                    current = exact;
                }
                else
                {
                    var matches = Directory.EnumerateFileSystemEntries(current)
                        .Where(p => string.Equals(Path.GetFileName(p), part, StringComparison.OrdinalIgnoreCase))
                        .Take(2).ToArray();
                    if (matches.Length != 1) return null;
                    current = matches[0];
                }

                // Do not follow symbolic links outside the asset tree.
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) return null;
            }

            return File.Exists(current) ? current : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (ArgumentException) { return null; }
    }

    private string? GetConfiguredFallback(string requestPath, string logPath)
    {
        return _fallbacks.TryGetValue(requestPath, out var fallbackPath) ? ResolveFallbackFile(logPath, fallbackPath) : null;
    }

    private string? ResolveFallbackFile(string logPath, string fallbackPath)
    {
        var fallbackFile = Path.GetFullPath(Path.Combine(env.WebRootPath, fallbackPath.TrimStart('/')));

        if (File.Exists(fallbackFile)) return fallbackFile;

        logger.LogError("Configured fallback for {RequestPath} doesn't exist: {FallbackFile}", logPath, fallbackFile);

        return null;
    }

    private async Task<bool> TryRecoverViralIconAsync(HttpContext context, string requestPath)
    {
        const string suffix = "_64x64.png";
        if (!requestPath.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ||
            !Regex.IsMatch(requestPath, @"/(?:feed_virals|virals|mun_material_icons)/", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return false;

        var stem = requestPath[..^suffix.Length];
        foreach (var alternate in new[] { "_75x75.png", "_75x75_burst.png" })
        {
            var file = FindCaseInsensitiveAsset(env.WebRootPath, stem + alternate);
            if (file is null) continue;
            byte[] bytes;
            try
            {
                bytes = _resizedViralIcons.TryGetValue(file, out var cached) ? cached :
                    _resizedViralIcons.Count < 256 ? _resizedViralIcons.GetOrAdd(file, RenderViralIcon) : RenderViralIcon(file);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or ArgumentException or InvalidOperationException)
            {
                logger.LogDebug(ex, "Unable to recover viral icon {Path}", requestPath);
                continue;
            }

            SetFallbackHeaders(context, "image/png");
            context.Response.Headers["X-CityVille-Asset"] = "same-icon-resized";
            context.Response.ContentLength = bytes.Length;
            if (!HttpMethods.IsHead(context.Request.Method))
                await context.Response.Body.WriteAsync(bytes, context.RequestAborted);
            return true;
        }
        return false;
    }

    private static byte[] RenderViralIcon(string file)
    {
        // Validate PNG signature and dimensions before decoding; only the known 75x75 source is accepted.
        using (var stream = File.OpenRead(file))
        {
            var header = new byte[24];
            stream.ReadExactly(header);
            if (!header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ||
                BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16, 4)) != 75 ||
                BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20, 4)) != 75)
                throw new InvalidDataException("Viral icon is not a 75x75 PNG");
        }
        using var source = SKBitmap.Decode(file);
        if (source is null || source.Width != 75 || source.Height != 75)
            throw new InvalidDataException("Invalid viral icon");
        using var resized = new SKBitmap(64, 64);
        using var canvas = new SKCanvas(resized);
        canvas.Clear(SKColors.Transparent);
        canvas.DrawBitmap(source, SKRect.Create(0, 0, 64, 64), SKSamplingOptions.Default);
        using var image = SKImage.FromBitmap(resized);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static byte[] RenderPlaceholder(string file, int height)
    {
        using var source = SKBitmap.Decode(file);
        if (source is null || height <= 0 || height > 8192 || source.Width <= 0 || (long)source.Width * height > 32_000_000)
            throw new InvalidDataException("Invalid construction placeholder dimensions");
        using var resized = new SKBitmap(source.Width, height);
        using var canvas = new SKCanvas(resized);

        canvas.Clear(SKColors.Transparent);
        canvas.DrawBitmap(source, SKRect.Create(0, height - source.Height, source.Width, source.Height), SKSamplingOptions.Default);

        using var image = SKImage.FromBitmap(resized);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);

        return data.ToArray();
    }

    private static async Task SendFallbackAsync(HttpContext context, string file, string contentType)
    {
        SetFallbackHeaders(context, contentType);
        context.Response.ContentLength = new FileInfo(file).Length;
        if (!HttpMethods.IsHead(context.Request.Method))
            await context.Response.SendFileAsync(file);
    }

    private static void SetFallbackHeaders(HttpContext context, string contentType)
    {
        context.Response.StatusCode = 200;
        context.Response.ContentType = contentType;
        // A fallback is not the requested asset. Retry after assets are restored.
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers.Remove("Expires");
    }
}