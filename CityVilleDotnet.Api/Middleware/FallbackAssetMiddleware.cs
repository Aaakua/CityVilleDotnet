using CityVilleDotnet.Api.Data;
using System.Collections.Concurrent;
using System.Buffers.Binary;
using System.Text.RegularExpressions;
using System.Xml.Linq;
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
    private static readonly Dictionary<string, (string Source, int Width, int Height)> LocalPreviews =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["/assets/hud/gift_button_ruby.png"] = ("/assets/consumables/ruby_mystery_gift_icon.png", 64, 64),
            ["/assets/hud/Action_Menu/crate_cursortool_icon.png"] = ("/assets/doobers/goods_doober.png", 65, 65),
            ["/assets/hud/Action_Menu/premium_crate_cursortool_icon.png"] = ("/assets/doobers/premium_goods_doober.png", 65, 65),
            ["/assets/feed_virals/viral_ignition_button_90x90.png"] = ("/assets/crafting/cars/ignition_button.png", 90, 90),
            ["/assets/feed_virals/viral_bucket_seats_90x90.png"] = ("/assets/crafting/cars/bucket_seats.png", 90, 90),
            ["/assets/feed_virals/viral_off_road_tires_90x90.png"] = ("/assets/crafting/cars/off_road_tires.png", 90, 90),
            ["/assets/feed_virals/viral_gps_system_90x90.png"] = ("/assets/crafting/cars/gps_system.png", 90, 90),
            ["/assets/roadattractions/dialogIcon/deco_panda_balloon_L6_SW.png"] = ("/assets/roadattractions/panda_balloon/deco_panda_balloon_L5_SW.png", 77, 104),
            ["/assets/roadattractions/dialogIcon/deco_labrador_balloon_s6_SW.png"] = ("/assets/roadattractions/labrador_balloon/deco_labrador_balloon_s5_SW.png", 77, 104),
            ["/assets/roadattractions/dialogIcon/deco_t_rex_balloon_L6_SW.png"] = ("/assets/roadattractions/t_rex_balloon/deco_t_rex_balloon_L5_SW.png", 77, 104),
            ["/assets/roadattractions/dialogIcon/deco_unicorn_balloon_L6_SW.png"] = ("/assets/roadattractions/pink_unicorn_balloon/deco_unicorn_balloon_L5_SW.png", 77, 104),
            ["/assets/roadattractions/virals/viral_helium_64x64.png"] = ("/assets/roadattractions/virals/viral_helium_75x75_burst.png", 64, 64),
            ["/assets/badges/energy_badge.png"] = ("/assets/hud/visit_energy_icon.png", 25, 25),
            ["/assets/badges/payroll_neighborBadge_collect.png"] = ("/assets/effects/rollCall/payroll_guitarPick_rewardBundle.png", 25, 25),
            ["/assets/badges/govRun_checkInIcon.png"] = ("/assets/effects/rollCall/govRun_checkInIcon.png", 24, 24),
            ["/assets/badges/neighborVisit_neighborBadge_socialHelp.png"] = ("/assets/missions/handshake_icon.png", 25, 25),
            ["/assets/badges/pumpkin_badge_neighbor_card_icon.png"] = ("/assets/HalloweenDecoration/Halloween_pumpkin/Halloween_pumpkin_75_icon.png", 25, 25),
            ["/assets/badges/train_badge_25x25_icon.png"] = ("/assets/train/train_32x32.png", 25, 25),
            ["/assets/municipals/mun_clerkoffice/upgrades_clerkoffice_level3.png"] = ("/assets/municipals/mun_clerkoffice/mun_clerkoffice_high_SW.png", 104, 79),
            ["/assets/municipals/mun_museum/upgrades_museum_level3.png"] = ("/assets/municipals/mun_museum/mun_museum_high_SW.png", 104, 103),
            ["/assets/municipals/mun_postoffice/upgrades_postOffice_level1.png"] = ("/assets/municipals/mun_postoffice/mun_postoffice_SW.png", 104, 73),
            ["/assets/spaceShuttle/rocket_fuel_icon.png"] = ("/assets/spaceShuttle/rocket_fuel_doober.png", 64, 64),
            ["/assets/cityatnight/iconCoins75x75.png"] = ("/assets/missions/have_of_coins.png", 75, 75),
            ["/assets/cityatnight/iconEnergy75x75.png"] = ("/assets/hud/visit_energy_icon.png", 75, 75),
            ["/assets/cityatnight/iconGoods75x75.png"] = ("/assets/doobers/goods2_doober.png", 75, 75),
            ["/assets/cityatnight/iconPermits75x75.png"] = ("/assets/leaderboards/rewards/permits.png", 75, 75),
        };

    internal static bool HasBalloonPreview(string path, HashSet<string> originals) =>
        path.StartsWith("assets/roadattractions/dialogIcon/", StringComparison.OrdinalIgnoreCase) &&
        LocalPreviews.TryGetValue("/" + path, out var spec) && originals.Contains(spec.Source[1..]);

    // Only the reviewed numbered routes may reuse an unnumbered icon. Keep the
    // glyphs independent of the host fonts and the archived PNGs read-only.
    private static readonly Dictionary<string, (string Family, int Stage)> QuestStages = BuildQuestStages();

    private static Dictionary<string, (string Family, int Stage)> BuildQuestStages()
    {
        var routes = new Dictionary<string, (string, int)>(StringComparer.OrdinalIgnoreCase);
        void Add(string family, int first, int last)
        {
            for (var stage = first; stage <= last; stage++)
                routes.Add($"/assets/missions/{family}{stage}_icon.png", (family, stage));
        }

        Add("glass_factory", 1, 2);
        Add("glass_factory_blue", 1, 2);
        Add("glass_factory_green", 1, 2);
        Add("glass_factory_yellow", 1, 2);
        Add("cruise_director", 1, 4);
        Add("cityville_sign", 1, 3);
        Add("mixed_tree", 1, 3);
        Add("equality_plaza", 2, 3);
        Add("vlad", 1, 4);
        Add("super_solar_municipal", 1, 3);
        Add("super_greenhouse", 1, 3);
        Add("windfarm", 1, 3);
        Add("new_staffing_agency", 1, 4);
        Add("permit_factory", 1, 3);
        Add("airport_globe", 2, 4);
        Add("amphitheater", 1, 3);
        Add("bus_station", 2, 3);
        Add("catamaran", 1, 3);
        Add("dcentral_park", 2, 3);
        Add("giant_mall", 1, 3);
        Add("aircraft_plane", 2, 3);
        Add("alien", 1, 3);
        Add("beach_party", 1, 4);
        Add("bella_shopping_bag", 1, 3);
        Add("briefcase", 3, 3);
        Add("casino", 2, 2);
        Add("city_at_night_saga1_", 1, 3);
        Add("country_club", 1, 3);
        return routes;
    }

    private byte[]? NumberedQuestIcon(string path)
    {
        if (!QuestStages.TryGetValue(path, out var icon)) return null;
        var source = FindCaseInsensitiveAsset(env.WebRootPath, $"/assets/missions/{icon.Family}0_icon.png");
        if (source is null) return null;
        using var bitmap = SKBitmap.Decode(source);
        if (bitmap is null || bitmap.Width != 64 || bitmap.Height != 64) return null;
        var outline = icon.Stage switch
        {
            1 => "M3 1 L12 0 L12 17 L5 17 L5 6 L2 6 Z",
            2 => "M0 5 Q2 -1 9 0 Q16 0 15 6 Q15 9 8 12 L15 12 L15 17 L0 17 L0 13 Q10 6 8 5 Q6 4 5 7 Z",
            3 => "M0 4 Q3 -1 10 0 Q18 2 13 8 Q19 14 11 17 Q4 19 0 14 L4 11 Q10 15 9 11 L6 10 L6 7 Q11 6 8 5 Q6 4 4 7 Z",
            4 => "M6 0 H13 V9 H16 V14 H13 V17 H7 V14 H0 V9 Z M7 5 L4 9 H7 Z",
            _ => throw new InvalidOperationException()
        };
        using var digit = SKPath.ParseSvgPathData(outline);
        digit.FillType = SKPathFillType.EvenOdd;
        using var canvas = new SKCanvas(bitmap);
        canvas.Translate(44, 41);
        canvas.RotateDegrees(5);
        using var paint = new SKPaint
        {
            Style = SKPaintStyle.Stroke, IsAntialias = true, StrokeWidth = 3.8f,
            StrokeJoin = SKStrokeJoin.Round, Color = new SKColor(49, 26, 17)
        };
        canvas.DrawPath(digit, paint);
        using var gradient = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, 17),
            new SKColor[] { new(255, 244, 71), new(255, 159, 0) }, SKShaderTileMode.Clamp);
        paint.Style = SKPaintStyle.Fill;
        paint.Shader = gradient;
        canvas.DrawPath(digit, paint);
        using var frame = SKImage.FromBitmap(bitmap);
        using var data = frame.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private byte[]? LocalPreview(string path)
    {
        if (!LocalPreviews.TryGetValue(path, out var spec) ||
            FindCaseInsensitiveAsset(env.WebRootPath, spec.Source) is not { } file)
            return null;
        using var bitmap = SKBitmap.Decode(file);
        if (bitmap is null || bitmap.Width < 1 || bitmap.Height < 1) return null;
        float scale = Math.Min(1f, Math.Min((float)spec.Width / bitmap.Width, (float)spec.Height / bitmap.Height));
        int width = Math.Max(1, (int)Math.Round(bitmap.Width * scale));
        int height = Math.Max(1, (int)Math.Round(bitmap.Height * scale));
        using var result = new SKBitmap(spec.Width, spec.Height);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        canvas.DrawBitmap(bitmap, SKRect.Create((spec.Width - width) / 2, (spec.Height - height) / 2, width, height),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var frame = SKImage.FromBitmap(result);
        using var data = frame.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private byte[]? TownHallPreview(string path)
    {
        const string folder = "/assets/municipals/mun_townhall/";
        var source = path[folder.Length..].ToLowerInvariant() switch
        {
            "upgrades_cityhall_level1.png" => "mun_townhall_SW.png",
            "upgrades_cityhall_level2.png" => "mun_cityhall_mid_SW.png",
            "upgrades_cityhall_level3.png" => "mun_cityhall_high_SW.png",
            _ => null
        };
        if (source is null || FindCaseInsensitiveAsset(env.WebRootPath, folder + source) is not { } file)
            return null;
        using var bitmap = SKBitmap.Decode(file);
        if (bitmap is null || bitmap.Width < 104 || bitmap.Height < 1 || bitmap.Height > bitmap.Width * 2)
            return null;
        int height = (int)Math.Round(104d * bitmap.Height / bitmap.Width);
        using var result = new SKBitmap(104, height);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        canvas.DrawBitmap(bitmap, SKRect.Create(0, 0, 104, height),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var frame = SKImage.FromBitmap(result);
        using var data = frame.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private readonly MaterialIconVariants _materials = new(env.WebRootPath, logger);
    private readonly Lazy<Dictionary<string, string>> _localArt = new(() => LocalArtwork.Index(env.WebRootPath, logger));
    private readonly Dictionary<string, string> _fallbacks = new(configuration.GetSection("assetFallbacks").Get<Dictionary<string, string>>() ?? [], StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<(string File, int Height), byte[]> _resizedPlaceholders = new();
    private readonly ConcurrentDictionary<string, byte[]> _resizedViralIcons = new(StringComparer.Ordinal);
    private readonly Lazy<UiIndex> _uiIconFallbacks = new(() => BuildUiIconFallbacks(env.WebRootPath));
    private readonly ConcurrentDictionary<int, byte[]> _neutralIcons = new();

    internal const string WildernessData2 = "/assets/wilderness/WildernessData/WildernessClientData2.txt";
    private const string SummerAdventurePromo = "/assets/market/promo/market2_promoPanel.summeradventure.jpg";
    private const string BuilderGoldPromo = "/assets/market/promo/market2_promoPanel.deco_builder_gold.jpg";
    private static readonly Lazy<byte[]> NeutralPromo = new(RenderNeutralPromo);

    public async Task InvokeAsync(HttpContext context)
    {
        // Static files have already had priority. Missing simulation data must not
        // reach a login/error page or be substituted with another terrain's data.
        if ((HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method)) &&
            string.Equals(context.Request.Path.Value, WildernessData2, StringComparison.OrdinalIgnoreCase))
        {
            var original = FindCaseInsensitiveAsset(env.WebRootPath, WildernessData2);
            if (original is not null)
            {
                context.Response.Headers["X-CityVille-Asset"] = "case-recovered";
                await SendFallbackAsync(context, original, "text/plain");
                return;
            }
            context.Response.StatusCode = 404;
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers["X-CityVille-Asset"] = "missing-world-data";
            logger.LogWarning("Original wilderness simulation data missing: {Path}", WildernessData2);
            return;
        }

        // The static-file middleware has already tried the exact path. A video
        // must never silently become a generic image, SWF or different clip.
        if ((HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method)) &&
            context.Request.Path.StartsWithSegments("/assets") &&
            LegacyVideoAssets.GetContentType(context.Request.Path.Value!) is { } videoType)
        {
            var original = FindCaseInsensitiveAsset(env.WebRootPath, context.Request.Path.Value!);
            context.Response.Headers.CacheControl = "no-store";
            if (original is null)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                context.Response.Headers["X-CityVille-Asset"] = "missing-video";
                logger.LogWarning("Original video asset missing: {Path}", context.Request.Path.Value!.Sanitize());
                return;
            }

            context.Response.Headers["X-CityVille-Asset"] = "case-recovered-video";
            logger.LogDebug("Serving local original video with recovered path: {Path}", context.Request.Path.Value!.Sanitize());
            // ASP.NET handles byte ranges, HEAD, content length and If-Range
            // without buffering the video into managed memory.
            await Results.File(original, videoType, lastModified: File.GetLastWriteTimeUtc(original),
                enableRangeProcessing: true).ExecuteAsync(context);
            return;
        }

        await next(context);

        if (!context.Response.HasStarted && context.Response.StatusCode == 404 &&
            (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method)) &&
            context.Request.Path.StartsWithSegments("/assets"))
        {
            var requestPath = context.Request.Path.Value!;
            // Pier_CompositeGate requests this exact stem. The extensionless file
            // can be a Flash cache container and must never be sent as an image.
            const string pier = "/assets/storage/storage_pier/storage_pier_icon";
            if (requestPath == pier)
            {
                var png = FindCaseInsensitiveAsset(env.WebRootPath, pier + ".png");
                if (png is null || new FileInfo(png).Length is < 33 or > 524288) return;
                var data = await File.ReadAllBytesAsync(png, context.RequestAborted);
                if (!data.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return;
                using var codec = SKCodec.Create(new MemoryStream(data));
                if (codec is null || codec.Info.Width is < 1 or > 512 || codec.Info.Height is < 1 or > 512) return;
                using var bitmap = new SKBitmap(codec.Info);
                if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success) return;
                SetFallbackHeaders(context, "image/png");
                context.Response.Headers["X-CityVille-Asset"] = "pier-icon-png";
                context.Response.ContentLength = data.Length;
                if (!HttpMethods.IsHead(context.Request.Method))
                    await context.Response.Body.WriteAsync(data, context.RequestAborted);
                return;
            }

            var logPath = requestPath.Sanitize();
            var extension = Path.GetExtension(logPath).ToLowerInvariant();
            var contentType = extension switch
            {
                ".xml" when requestPath == WeatherPanel.Layout => "application/xml",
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

                if (requestPath.StartsWith("/assets/municipals/mun_townhall/upgrades_", StringComparison.OrdinalIgnoreCase) &&
                    TownHallPreview(requestPath) is { } preview)
                {
                    SetFallbackHeaders(context, "image/png");
                    context.Response.Headers["X-CityVille-Asset"] = "town-hall-preview";
                    context.Response.ContentLength = preview.Length;
                    if (!HttpMethods.IsHead(context.Request.Method))
                        await context.Response.Body.WriteAsync(preview, context.RequestAborted);
                    return;
                }

                if (requestPath == WeatherPanel.Notice &&
                    FindCaseInsensitiveAsset(env.WebRootPath, WeatherPanel.Umbrella) is { } umbrella)
                {
                    context.Response.Headers["X-CityVille-Asset"] = "weather-umbrella";
                    await SendFallbackAsync(context, umbrella, "image/png");
                    return;
                }

                if (WeatherPanel.Find(requestPath) is { } forecast)
                {
                    SetFallbackHeaders(context, contentType);
                    context.Response.Headers["X-CityVille-Asset"] = requestPath == WeatherPanel.Layout
                        ? "weather-layout" : "weather-icon";
                    context.Response.ContentLength = forecast.Length;
                    if (!HttpMethods.IsHead(context.Request.Method))
                        await context.Response.Body.WriteAsync(forecast, context.RequestAborted);
                    return;
                }

                if (WhaleAtlasFallback.Find(requestPath) is not null)
                {
                    if (await TryRecoverWhaleAtlasAsync(context, requestPath)) return;
                    // Do not continue to generic image fallbacks for an animated atlas.
                    context.Response.Headers["X-CityVille-Asset"] = "missing-whale-atlas";
                    context.Response.Headers.CacheControl = "no-store";
                    logger.LogWarning("Missing compatible whale animation: {Path}", logPath);
                    return;
                }

                if ((extension is ".png" or ".jpg") && _localArt.Value.TryGetValue(requestPath, out var sprite) && File.Exists(sprite))
                {
                    context.Response.Headers["X-CityVille-Asset"] = "generated-local";
                    await SendFallbackAsync(context, sprite, contentType);
                    return;
                }

                if (extension == ".png" && NumberedQuestIcon(requestPath) is { } numbered)
                {
                    SetFallbackHeaders(context, "image/png");
                    context.Response.Headers["X-CityVille-Asset"] = "mission-stage";
                    context.Response.ContentLength = numbered.Length;
                    if (!HttpMethods.IsHead(context.Request.Method))
                        await context.Response.Body.WriteAsync(numbered, context.RequestAborted);
                    return;
                }

                if (extension == ".png" && LocalPreview(requestPath) is { } localPreview)
                {
                    SetFallbackHeaders(context, "image/png");
                    context.Response.Headers["X-CityVille-Asset"] = requestPath.StartsWith("/assets/roadattractions/", StringComparison.OrdinalIgnoreCase)
                        ? "balloon-art" : requestPath.StartsWith("/assets/hud/", StringComparison.OrdinalIgnoreCase) ||
                          requestPath.StartsWith("/assets/feed_virals/", StringComparison.OrdinalIgnoreCase)
                            ? "item-preview" : "neighbor-art";
                    context.Response.ContentLength = localPreview.Length;
                    if (!HttpMethods.IsHead(context.Request.Method))
                        await context.Response.Body.WriteAsync(localPreview, context.RequestAborted);
                    return;
                }

                if (WaterfallArt.Find(requestPath) is { } falls)
                {
                    var bytes = falls.Render(env.WebRootPath);
                    if (bytes is not null)
                    {
                        SetFallbackHeaders(context, "image/png");
                        context.Response.Headers["X-CityVille-Asset"] = falls.Frames > 1 ? "waterfall-flow" : "waterfall-stage";
                        context.Response.ContentLength = bytes.Length;
                        if (!HttpMethods.IsHead(context.Request.Method))
                            await context.Response.Body.WriteAsync(bytes, context.RequestAborted);
                        return;
                    }
                    if (falls.Frames > 1)
                    {
                        context.Response.StatusCode = StatusCodes.Status404NotFound;
                        context.Response.Headers["X-CityVille-Asset"] = "missing-waterfall-atlas";
                        context.Response.Headers.CacheControl = "no-store";
                        return;
                    }
                }

                if (AuditedArchiveAliases.Find(env.WebRootPath, requestPath) is { } archiveDonor)
                {
                    context.Response.Headers["X-CityVille-Asset"] = "audited-archive-alias";
                    await SendFallbackAsync(context, archiveDonor, "image/png");
                    return;
                }

                if (await TryRecoverOriginalMapIconAsync(context, requestPath)) return;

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
                if (extension == ".png" && ReviewedAtlases.Find(env.WebRootPath, requestPath) is { } atlas)
                {
                    SetFallbackHeaders(context, "image/png");
                    context.Response.Headers["X-CityVille-Asset"] = "reviewed-atlas";
                    context.Response.ContentLength = atlas.Length;
                    if (!HttpMethods.IsHead(context.Request.Method))
                        await context.Response.Body.WriteAsync(atlas, context.RequestAborted);
                    return;
                }

                var relocated = FindKnownFolderAlias(env.WebRootPath, requestPath);
                if (relocated is not null)
                {
                    logger.LogDebug("Recovered original named image via folder alias: {RequestPath}", logPath);
                    context.Response.Headers["X-CityVille-Asset"] = "folder-alias";
                    await SendFallbackAsync(context, relocated, contentType);
                    return;
                }

                if (NoticeSprite.Find(requestPath) is { } notice && notice.Render(env.WebRootPath) is { } noticeBytes)
                {
                    SetFallbackHeaders(context, "image/png");
                    context.Response.Headers["X-CityVille-Asset"] = "notice-adapted";
                    context.Response.ContentLength = noticeBytes.Length;
                    if (!HttpMethods.IsHead(context.Request.Method))
                        await context.Response.Body.WriteAsync(noticeBytes, context.RequestAborted);
                    return;
                }

                if (RoadSprite.Find(requestPath) is { } road && road.Render(env.WebRootPath) is { } roadBytes)
                {
                    SetFallbackHeaders(context, "image/png");
                    context.Response.Headers["X-CityVille-Asset"] = "road-material";
                    context.Response.ContentLength = roadBytes.Length;
                    if (!HttpMethods.IsHead(context.Request.Method))
                        await context.Response.Body.WriteAsync(roadBytes, context.RequestAborted);
                    return;
                }

                if (SiteSprite.Find(requestPath) is { } site && site.Render(env.WebRootPath) is { } pixels)
                {
                    SetFallbackHeaders(context, "image/png");
                    context.Response.Headers["X-CityVille-Asset"] = site.Train ? "rail-single-frame" : "site-scaled";
                    context.Response.ContentLength = pixels.Length;
                    if (!HttpMethods.IsHead(context.Request.Method))
                        await context.Response.Body.WriteAsync(pixels, context.RequestAborted);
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

                if (CropMasteryArt.Relevant(requestPath) && await TryCropMasteryAsync(context, requestPath)) return;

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

                if (await TryRecoverUiIconAsync(context, requestPath)) return;

                // The surviving original market panels are 207x331. A 40x40
                // generic image is stretched/distorted by the legacy market.
                // Only the two verified missing promotions get an explicitly neutral panel.
                if (string.Equals(requestPath, SummerAdventurePromo, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(requestPath, BuilderGoldPromo, StringComparison.OrdinalIgnoreCase))
                {
                    var bytes = NeutralPromo.Value;
                    SetFallbackHeaders(context, "image/jpeg");
                    context.Response.Headers["X-CityVille-Asset"] = "missing-promo-neutral";
                    context.Response.ContentLength = bytes.Length;
                    if (!HttpMethods.IsHead(context.Request.Method))
                        await context.Response.Body.WriteAsync(bytes, context.RequestAborted);
                    logger.LogWarning("Original market promotion missing: {Path}; serving neutral panel", requestPath);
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

    private async Task<bool> TryRecoverWhaleAtlasAsync(HttpContext context, string requestPath)
    {
        var spec = WhaleAtlasFallback.Find(requestPath);
        if (spec is null) return false;
        byte[]? result = null;
        var provenance = "reconstructed-whale-atlas";
        try
        {
            async Task<byte[]?> ReadLocal(string path)
            {
                if (FindCaseInsensitiveAsset(env.WebRootPath,path) is not { } file ||
                    new FileInfo(file).Length is < 33 or > 4_194_304) return null;
                return await File.ReadAllBytesAsync(file,context.RequestAborted);
            }
            // An original with the known extra-underscore spelling wins over reconstruction.
            if (requestPath.Contains("sad_anim_SE_", StringComparison.OrdinalIgnoreCase))
            {
                var alias = requestPath.Contains("SE__", StringComparison.OrdinalIgnoreCase)
                    ? WhaleAtlasFallback.MamaFolder + "deco_whale_rescue_mama_sad_anim_SE_24_130x94.png"
                    : WhaleAtlasFallback.MamaFolder + "deco_whale_rescue_mama_sad_anim_SE__24_130x94.png";
                if (await ReadLocal(alias) is { } bytes && WhaleAtlasFallback.IsCompatible(bytes,spec))
                {
                    result=bytes;
                    provenance="same-atlas-spelling-candidate";
                }
            }
            // Prefer surviving original same-stage orientation to baby-derived art.
            if (result is null && requestPath.StartsWith(WhaleAtlasFallback.MamaFolder,StringComparison.OrdinalIgnoreCase) &&
                FindAlternateAngle(env.WebRootPath,requestPath) is { } other &&
                new FileInfo(other).Length is >= 33 and <= 4_194_304)
            {
                var bytes=await File.ReadAllBytesAsync(other,context.RequestAborted);
                if (WhaleAtlasFallback.IsCompatible(bytes,spec))
                {
                    result=bytes;
                    provenance="alternate-angle";
                }
            }
            if (result is null)
            {
                foreach (var east in new[] { spec.East,!spec.East })
                {
                    if (await ReadLocal(east?WhaleAtlasFallback.BabySe:WhaleAtlasFallback.BabySw) is not { } bytes) continue;
                    result=WhaleAtlasFallback.AdaptBaby(bytes,spec,east);
                    if(result is not null) break;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            logger.LogWarning(ex,"Unable to reconstruct whale animation {Path}",requestPath);
            return false;
        }
        if(result is null) return false;
        SetFallbackHeaders(context,"image/png");
        context.Response.Headers["X-CityVille-Asset"]=provenance;
        context.Response.ContentLength=result.Length;
        if(!HttpMethods.IsHead(context.Request.Method))
            await context.Response.Body.WriteAsync(result,context.RequestAborted);
        return true;
    }

    private async Task<bool> TryCropMasteryAsync(HttpContext context, string requestPath)
    {
        if (!_uiIconFallbacks.Value.Crops.TryGetValue(requestPath, out var spec) ||
            FindCaseInsensitiveAsset(env.WebRootPath, spec.Source) is not { } file) return false;
        byte[]? bytes;
        try
        {
            if (new FileInfo(file).Length > 1_000_000) return false;
            bytes = spec.Render(await File.ReadAllBytesAsync(file, context.RequestAborted));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            logger.LogDebug(ex, "Invalid crop artwork for {Path}", requestPath);
            return false;
        }
        if (bytes is null) return false;
        SetFallbackHeaders(context, "image/png");
        context.Response.Headers["X-CityVille-Asset"] = spec.Role;
        context.Response.ContentLength = bytes.Length;
        if (!HttpMethods.IsHead(context.Request.Method))
            await context.Response.Body.WriteAsync(bytes, context.RequestAborted);
        return true;
    }

    private async Task<bool> TryRecoverOriginalMapIconAsync(HttpContext context, string requestPath)
    {
        var spec = OriginalIconMapFallback.Find(requestPath);
        if (spec is null || FindCaseInsensitiveAsset(env.WebRootPath, spec.Icon) is not { } file) return false;
        byte[]? bytes;
        try
        {
            if (new FileInfo(file).Length > 1_000_000) return false;
            bytes = OriginalIconMapFallback.Render(await File.ReadAllBytesAsync(file, context.RequestAborted), spec);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            logger.LogWarning(ex, "Unable to reconstruct optional map sprite {Path}", requestPath);
            return false;
        }
        if (bytes is null) return false;
        SetFallbackHeaders(context, "image/png");
        context.Response.Headers["X-CityVille-Asset"] = "same-object-icon-map";
        context.Response.ContentLength = bytes.Length;
        if (!HttpMethods.IsHead(context.Request.Method))
            await context.Response.Body.WriteAsync(bytes, context.RequestAborted);
        return true;
    }

    private async Task<bool> TryRecoverViralIconAsync(HttpContext context, string requestPath)
    {
        const string suffix = "_64x64.png";
        if (!requestPath.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            return false;

        // Some genuine quest/material icons live in object-specific directories rather
        // than the usual viral folders. Require an indexed UI reference for those routes.
        if (!Regex.IsMatch(requestPath, @"/(?:feed_virals|virals|mun_material_icons|missions|recipes|quest_icons|feed_quests|doobers/wonder_craft)/", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) &&
            !_uiIconFallbacks.Value.Paths.ContainsKey(requestPath))
            return false;

        var stem = requestPath[..^suffix.Length];
        foreach (var alternate in new[] { "_75x75.png", "_75x75_burst.png" })
        {
            var file = FindCaseInsensitiveAsset(env.WebRootPath, stem + alternate);
            // Glass factory reward icons were archived one directory above their requested route.
            if (file is null && stem.StartsWith("/assets/recipes/doobers/viral_factory_glass_pole_", StringComparison.OrdinalIgnoreCase))
                file = FindCaseInsensitiveAsset(env.WebRootPath, "/assets/recipes/" + Path.GetFileName(stem) + alternate);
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


    // The magenta default is retained for map art: a missing icon must not turn into a fake
    // building texture. Index only the actual quest/HUD/store icon references in original XML.
    private sealed record UiIndex(Dictionary<string, string?> Paths, Dictionary<string, QuestIconLink> Quests, Dictionary<string, CropMasteryArt> Crops, Dictionary<string, CatalogPortrait> Portraits);

    private static UiIndex BuildUiIconFallbacks(string root)
    {
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var mapArt = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static string? IconPath(string? raw) => raw is not null &&
            raw.StartsWith("assets/", StringComparison.OrdinalIgnoreCase) &&
            raw.EndsWith(".png", StringComparison.OrdinalIgnoreCase) &&
            !raw.Split('/').Any(p => p is "." or ".." || p.Contains('\\') || p.Contains(':')) ? "/" + raw : null;
        void Add(string? raw, string? donor = null)
        {
            var path = IconPath(raw);
            if (path is null) return;
            var source = IconPath(donor);
            if (result.TryGetValue(path, out var previous) && previous != source) result[path] = null;
            else result.TryAdd(path, source);
        }
        var game = XDocument.Load(Path.Combine(root, "gameSettings.xml"));
        foreach (var item in game.Descendants("items").Elements("item"))
        {
            foreach (var group in item.Elements("image").Where(i => (string?)i.Attribute("name") != "icon"))
                foreach (var a in group.DescendantsAndSelf().Attributes("url"))
                    if (IconPath(a.Value) is { } mapPath) mapArt.Add(mapPath);
            var donor = item.Elements("image").Where(i => (string?)i.Attribute("name") == "static")
                .SelectMany(i => i.Elements("image").Where(e => (string?)e.Attribute("type") == "building"))
                .Select(e => (string?)e.Attribute("url"))
                .FirstOrDefault(v => IconPath(v) is { } p && FindCaseInsensitiveAsset(root, p) is not null);
            foreach (var icon in item.Elements("image").Where(i => (string?)i.Attribute("name") == "icon"))
                foreach (var a in icon.DescendantsAndSelf().Attributes("url")) Add(a.Value, donor);
        }
        foreach (var icon in game.Descendants("icons").Elements("icon"))
            foreach (var image in icon.Elements("image").Where(i => i.Attribute("numFrames") is null && i.Attribute("frameWidth") is null))
                foreach (var a in image.DescendantsAndSelf().Attributes("url")) Add(a.Value);
        var quests = XDocument.Load(Path.Combine(root, "questSettings.xml"));
        foreach (var quest in quests.Descendants())
            foreach (var attr in quest.Attributes().Where(a => a.Name.LocalName.Contains("icon", StringComparison.OrdinalIgnoreCase) ||
                (quest.Name.LocalName == "quest" && a.Name.LocalName == "url"))) Add(attr.Value);
        // Equality District questSettings.xml references stages 1–3, but only stage 0
        // survives in the 2012 archive. Preserve the original quest IDs and objectives.
        // This is an explicit same-chain visual fallback, not a generic stage-number guess.
        for (var stage = 1; stage <= 3; stage++)
            result[$"/assets/missions/equality_district{stage}_icon.png"] = "/assets/missions/equality_district0_icon.png";

        // Original 2012 questSettings.xml references the same chain art for each of
        // these quests. Only stage 0 survives in the supplied archive; never substitute
        // unrelated character portraits or modify quest objectives.
        foreach (var family in new[] { "mixed_tree", "panda_balloon" })
            for (var stage = 1; stage <= 3; stage++)
                result[$"/assets/missions/{family}{stage}_icon.png"] = $"/assets/missions/{family}0_icon.png";

        // Verified surviving Saturn art belongs to the same space-shuttle mission family.
        foreach (var stage in new[] { 0, 1 })
            result[$"/assets/missions/saturn{stage}_icon.png"] = "/assets/spaceShuttle/Destinations/destination_saturn.png";
        // The 104px portraits are generated by the client from the powerstation stage names.
        for (var stage = 0; stage <= 3; stage++)
        {
            var stem = $"/assets/municipals/mun_powerstation/dtwn_mun_powerstation{stage:00}";
            result[stem + "_104.png"] = stem + "_icon.png";
        }
        foreach (var pair in Lab104Portraits) result[pair.Key] = pair.Value;
        foreach (var pair in WhaleRescueUiDonors) result[pair.Key] = pair.Value;
        foreach (var path in mapArt) result.Remove(path);
        return new(result, QuestIconLink.Build(root, game, quests, mapArt, IconPath), CropMasteryArt.Index(game, root, IconPath), CatalogPortrait.Index(game, IconPath));
    }

    // Audited UI-only paths: exact material art, or explicitly marked same-event approximations.
    // Never use these portraits as missing map atlases or change upgrade/quest logic.
    private static readonly Dictionary<string, string> WhaleRescueUiDonors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/assets/feed_virals/whale_rescue/viral_whalerescue_spyglass_75x75.png"] = "/assets/feed_virals/whale_rescue/viral_whalerescue_spyglass_64x64.png",
        ["/assets/feed_virals/whale_rescue/viral_whalerescue_clippers_75x75.png"] = "/assets/feed_virals/whale_rescue/viral_whalerescue_clippers_64x64.png",
        ["/assets/feed_virals/whale_rescue/viral_whalerescue_algae_75x75.png"] = "/assets/feed_virals/whale_rescue/viral_whalerescue_algae_64x64.png",
        ["/assets/feed_virals/whale_rescue/viral_whalerescue_salve_75x75.png"] = "/assets/feed_virals/whale_rescue/viral_whalerescue_salve_64x64.png",
        ["/assets/missions/mama_whale1_icon.png"] = "/assets/missions/mama_whale0_icon.png",
        ["/assets/missions/mama_whale2_icon.png"] = "/assets/missions/mama_whale4_icon.png",
        ["/assets/missions/mama_whale3_icon.png"] = "/assets/missions/mama_whale6_icon.png",
        ["/assets/toaster/whaleRescue_toasters_baby01.png"] = "/assets/missions/mama_baby_whale0_icon.png",
        ["/assets/toaster/whaleRescue_toasters_motherSad.png"] = "/assets/missions/mama_whale6_icon.png",
        ["/assets/toaster/whaleRescue_toasters_babyALL.png"] = "/assets/feed_virals/whale_rescue/viral_mama_baby_whale_90x90_burst.png",
    };

    private static readonly Dictionary<string, string> Lab104Portraits = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/assets/road/bridge/deco_bridge_upgrade_03/deco_bridge03_104.png"] = "/assets/road/bridge/deco_bridge_upgrade_03/deco_bridge03_icon.png",
        ["/assets/road/bridge/deco_bridge_upgrade_04/deco_bridge04_104.png"] = "/assets/road/bridge/deco_bridge_upgrade_04/deco_bridge04_icon.png",
        ["/assets/honeymoonSailboat/mun_marriage_bureau/mun_marriage_bureau_icon104.png"] = "/assets/honeymoonSailboat/mun_marriage_bureau/mun_marriage_bureau_icon75.png",
        ["/assets/honeymoonSailboat/bus_honeymoon_house/bus_honeymoon_house_icon104.png"] = "/assets/honeymoonSailboat/bus_honeymoon_house/bus_honeymoon_house_icon75.png",
        ["/assets/municipals/mun_fish_hatchery/mun_fish_hatchery_lv3_104.png"] = "/assets/municipals/mun_fish_hatchery/mun_fish_hatchery_lv3_icon.png",
        ["/assets/neighborhoods/neig_neighborhood22/neig_neighborhood22_lv4_104.png"] = "/assets/neighborhoods/neig_neighborhood22/neig_neighborhood22_lv4_icon.png",
        ["/assets/area51/mun_area51/mun_area51_lv1_104.png"] = "/assets/area51/mun_area51/mun_area51_lv1_icon.png",
        ["/assets/area51/mun_area51/mun_area51_lv2_104.png"] = "/assets/area51/mun_area51/mun_area51_lv2_icon.png",
        ["/assets/area51/mun_area51/mun_area51_lv3_104.png"] = "/assets/area51/mun_area51/mun_area51_lv3_icon.png",
        ["/assets/area51/mun_area51/mun_area51_lv4_104.png"] = "/assets/area51/mun_area51/mun_area51_lv4_icon.png",
        ["/assets/area51/mun_area51/mun_area51_lv6_104.png"] = "/assets/area51/mun_area51/mun_area51_lv6_icon.png",
        ["/assets/wonders/the_louvre/won_museum_104.png"] = "/assets/wonders/the_louvre/won_museum_icon.png",
        ["/assets/wonders/sydney_opera/won_operahouse_SW_104.png"] = "/assets/wonders/sydney_opera/won_operahouse_SW_icon.png",
        ["/assets/municipals/mun_gumdrop_factory/mun_gumdrop_factory_104.png"] = "/assets/municipals/mun_gumdrop_factory/mun_gumdrop_factory_icon.png",
    };

    private async Task<bool> TryRecoverUiIconAsync(HttpContext context, string requestPath)
    {
        if (!requestPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return false;
        var lookup = _uiIconFallbacks.Value;
        var indexed = lookup.Paths.TryGetValue(requestPath, out var donor);
        var chain = false;
        // Keep existing material variants byte-for-byte, including their sampling and headers.
        var bytes = donor is null ? _materials.Resolve(requestPath) : null;
        if (bytes is not null)
            context.Response.Headers["X-CityVille-Asset"] = "same-material-variant";
        else if (indexed && donor is null && lookup.Quests.TryGetValue(requestPath, out var linked))
        {
            donor = linked.Source;
            chain = linked.SameChain;
        }
        // Explicit square size in the icon name, including chapter icons (120x120).
        // Bound the supported sizes and the neutral-icon cache.
        var sizeMatch = Regex.Match(requestPath, @"_(32|40|48|50|64|75|80|90|96|100|120|128|150|160|192|200|256)x\1(?:_icon|_burst)?\.png$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var defaultSize = requestPath.StartsWith("/assets/missions/", StringComparison.OrdinalIgnoreCase) ? 64 : 75;
        var size = sizeMatch.Success && int.TryParse(sizeMatch.Groups[1].Value, out var parsedSize) ? parsedSize :
            (Lab104Portraits.ContainsKey(requestPath) ||
            (requestPath.StartsWith("/assets/municipals/mun_powerstation/", StringComparison.OrdinalIgnoreCase) &&
            requestPath.EndsWith("_104.png", StringComparison.OrdinalIgnoreCase))) ? 104 : defaultSize;
        if (donor is not null && FindCaseInsensitiveAsset(env.WebRootPath, donor) is { } source)
        {
            try
            {
                // Decode and serve the same snapshot; do not read the donor twice.
                var original = await File.ReadAllBytesAsync(source, context.RequestAborted);
                if (original.Length < 33 ||
                    !original.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ||
                    BinaryPrimitives.ReadUInt32BigEndian(original.AsSpan(8, 4)) != 13 ||
                    !original.AsSpan(12, 4).SequenceEqual("IHDR"u8))
                    throw new InvalidDataException("Icon donor is not a PNG");
                var sourceWidth = BinaryPrimitives.ReadInt32BigEndian(original.AsSpan(16, 4));
                var sourceHeight = BinaryPrimitives.ReadInt32BigEndian(original.AsSpan(20, 4));
                if (sourceWidth <= 0 || sourceHeight <= 0 || (long)sourceWidth * sourceHeight > 32_000_000)
                    throw new InvalidDataException("Invalid icon donor dimensions");
                using var image = SKBitmap.Decode(original);
                if (image is null || image.Width != sourceWidth || image.Height != sourceHeight)
                    throw new InvalidDataException("Unable to decode icon donor");

                if (image.Width == size && image.Height == size)
                {
                    bytes = original;
                }
                else
                {
                    using var thumb = new SKBitmap(size, size);
                    using var canvas = new SKCanvas(thumb);
                    canvas.Clear(SKColors.Transparent);
                    var factor = Math.Min((size - 6f) / image.Width, (size - 6f) / image.Height);
                    var width = image.Width * factor;
                    var height = image.Height * factor;
                    canvas.DrawBitmap(image, SKRect.Create((size-width)/2, (size-height)/2, width, height), SKSamplingOptions.Default);
                    using var output = SKImage.FromBitmap(thumb);
                    using var data = output.Encode(SKEncodedImageFormat.Png, 100);
                    bytes = data.ToArray();
                }
                context.Response.Headers["X-CityVille-Asset"] = chain || WhaleRescueUiDonors.ContainsKey(requestPath) &&
                    (requestPath.StartsWith("/assets/missions/", StringComparison.OrdinalIgnoreCase) ||
                     requestPath.StartsWith("/assets/toaster/", StringComparison.OrdinalIgnoreCase))
                    ? "same-event-thumbnail" : "same-item-thumbnail";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or InvalidOperationException)
            {
                logger.LogWarning(ex, "Skipping incompatible optional icon donor {Path}", requestPath);
            }
        }
        if (bytes is null && donor is not null)
        {
            bytes = _materials.Resolve(requestPath);
            if (bytes is not null)
                context.Response.Headers["X-CityVille-Asset"] = "same-material-variant";
        }
        if (bytes is null && !indexed && lookup.Portraits.TryGetValue(requestPath, out var portrait))
        {
            bytes = portrait.Render(env.WebRootPath, out var usedModel);
            if (bytes is not null)
                context.Response.Headers["X-CityVille-Asset"] = usedModel ? "catalog-portrait-model" : "catalog-portrait-icon";
        }
        if (bytes is null)
        {
            if (!indexed) return false;
            bytes = _neutralIcons.GetOrAdd(size, RenderNeutralIcon);
            context.Response.Headers["X-CityVille-Asset"] = "missing-ui-icon";
        }
        SetFallbackHeaders(context, "image/png");
        context.Response.ContentLength = bytes.Length;
        if (!HttpMethods.IsHead(context.Request.Method))
            await context.Response.Body.WriteAsync(bytes, context.RequestAborted);
        return true;
    }

    private static byte[] RenderNeutralPromo()
    {
        using var bitmap = new SKBitmap(207, 331);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(new SKColor(232, 242, 249));
        using var output = SKImage.FromBitmap(bitmap);
        using var data = output.Encode(SKEncodedImageFormat.Jpeg, 95);
        return data.ToArray();
    }

    private static byte[] RenderNeutralIcon(int size)
    {
        using var bitmap = new SKBitmap(size, size);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        canvas.Scale(size / 75f);
        using var paint = new SKPaint { IsAntialias = true, Color = new SKColor(231, 242, 249) };
        canvas.DrawRoundRect(new SKRect(3, 3, 72, 72), 10, 10, paint);
        paint.Color = new SKColor(64, 109, 139);
        paint.Style = SKPaintStyle.Stroke;
        paint.StrokeWidth = 3;
        canvas.DrawRoundRect(new SKRect(3, 3, 72, 72), 10, 10, paint);
        paint.StrokeWidth = 7;
        paint.StrokeCap = SKStrokeCap.Round;
        // Draw with supported canvas primitives rather than obsolete mutable SKPath methods.
        canvas.DrawArc(new SKRect(24, 14, 53, 43), 180, 260, false, paint);
        canvas.DrawLine(39, 42, 37, 48, paint);
        paint.Style = SKPaintStyle.Fill;
        canvas.DrawCircle(37, 59, 4, paint);
        using var output = SKImage.FromBitmap(bitmap);
        using var data = output.Encode(SKEncodedImageFormat.Png, 100);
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