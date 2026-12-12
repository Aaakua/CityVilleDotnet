using CityVilleDotnet.Api.Middleware;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;

namespace CityVilleDotnet.Test.Integration;

// Use the existing collection fixture so the global game settings are initialized
// before the middleware looks up construction placeholders.
[Collection("Database")]
public sealed class AssetRecoveryTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "cityville-assets-" + Guid.NewGuid().ToString("N"));

    public AssetRecoveryTests()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, "gameSettings.xml"), "<gameSettings><items /></gameSettings>");
        File.WriteAllText(Path.Combine(_root, "questSettings.xml"), """
            <quests><quest name="test"><task icon_url="assets/aircraft_carrier/viral_crate_stamp_64x64.png" /></quest></quests>
            """);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task EqualityDistrict_UsesSurvivingChainIcon(int stage)
    {
        WriteIcon("assets/missions/equality_district0_icon.png", 64);
        var response = await Request($"/assets/missions/equality_district{stage}_icon.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("same-item-thumbnail", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 64);
    }

    [Theory]
    [InlineData("mixed_tree", 1)]
    [InlineData("mixed_tree", 2)]
    [InlineData("mixed_tree", 3)]
    [InlineData("panda_balloon", 1)]
    [InlineData("panda_balloon", 2)]
    [InlineData("panda_balloon", 3)]
    public async Task OriginalQuestChain_UsesSurvivingStageZeroIcon(string family, int stage)
    {
        WriteIcon($"assets/missions/{family}0_icon.png", 64);
        var response = await Request($"/assets/missions/{family}{stage}_icon.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("same-item-thumbnail", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 64);
    }

    [Fact]
    public async Task SameSizeQuestIcon_PreservesOriginalBytes()
    {
        const string donor = "assets/missions/equality_district0_icon.png";
        WriteIcon(donor, 64);
        var original = File.ReadAllBytes(Path.Combine(_root, donor));
        var response = await Request("/assets/missions/equality_district1_icon.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal(original, ((MemoryStream)response.Body).ToArray());
        Assert.Equal((long)original.Length, response.ContentLength);
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task DifferentSizeQuestIcon_StillAdaptsToRequestedDimensions()
    {
        WriteIcon("assets/missions/equality_district0_icon.png", 75);
        var response = await Request("/assets/missions/equality_district1_icon.png");
        Assert.Equal(200, response.StatusCode);
        AssertIcon(response, 64);
    }

    [Fact]
    public async Task MislabeledJpegDonor_DoesNotServeJpegAsPng()
    {
        const string donor = "assets/missions/equality_district0_icon.png";
        WriteIcon(donor, 64);
        var path = Path.Combine(_root, donor);
        using var bitmap = SKBitmap.Decode(path);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 100);
        File.WriteAllBytes(path, data.ToArray());
        var response = await Request("/assets/missions/equality_district1_icon.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("missing-ui-icon", response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("image/png", response.ContentType);
        AssertIcon(response, 64);
    }

    [Fact]
    public async Task TruncatedPngDonor_UsesNeutralIcon()
    {
        const string donor = "assets/missions/equality_district0_icon.png";
        WriteIcon(donor, 64);
        var path = Path.Combine(_root, donor);
        File.WriteAllBytes(path, File.ReadAllBytes(path)[..24]);
        var response = await Request("/assets/missions/equality_district1_icon.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("missing-ui-icon", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 64);
    }

    [Fact]
    public async Task MissingChainDonor_UsesNeutralIconRatherThanUnrelatedArt()
    {
        WriteIcon("assets/missions/panda_balloon0_icon.png", 64);
        var response = await Request("/assets/missions/mixed_tree3_icon.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("missing-ui-icon", response.Headers["X-CityVille-Asset"].ToString());
    }

    [Fact]
    public async Task IndexedQuestIconOutsideViralFolder_ResizesSameStem()
    {
        WriteIcon("assets/aircraft_carrier/viral_crate_stamp_75x75_burst.png", 75);
        var response = await Request("/assets/aircraft_carrier/viral_crate_stamp_64x64.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("same-icon-resized", response.Headers["X-CityVille-Asset"].ToString());
        AssertIcon(response, 64);
    }

    [Fact]
    public async Task UnindexedMapArt_IsNotResizedAsIcon()
    {
        WriteIcon("assets/buildings/unknown_75x75.png", 75);
        var response = await Request("/assets/buildings/unknown_64x64.png");
        Assert.Equal(404, response.StatusCode);
        Assert.Equal("missing", response.Headers["X-CityVille-Asset"].ToString());
    }

    [Fact]
    public async Task IncorrectSourceDimensions_AreNotAccepted()
    {
        WriteIcon("assets/aircraft_carrier/viral_crate_stamp_75x75_burst.png", 80);
        var response = await Request("/assets/aircraft_carrier/viral_crate_stamp_64x64.png");
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("missing-ui-icon", response.Headers["X-CityVille-Asset"].ToString());
    }

    [Fact]
    public async Task OriginalSuccessfulResponse_IsNotReplaced()
    {
        WriteIcon("assets/missions/equality_district0_icon.png", 64);
        var response = await Request("/assets/missions/equality_district1_icon.png", 200);
        Assert.Equal(200, response.StatusCode);
        Assert.False(response.Headers.ContainsKey("X-CityVille-Asset"));
        Assert.Equal(0, response.Body.Length);
    }

    [Theory]
    [InlineData(1,137,240)]
    [InlineData(2,152,302)]
    [InlineData(3,161,344)]
    [InlineData(4,167,344)]
    [InlineData(5,178,392)]
    [InlineData(6,178,430)]
    public async Task WaterTower_UsesOwnOriginalIcon(int level,int width,int height)
    {
        var prefix = "assets/skyscrapers/sky_water_skyscraper/sky_water_skyscraper_lv"+level;
        WriteIcon(prefix+"_icon.png",75);
        var response=await Request("/"+prefix+"_SW.png");
        Assert.Equal(200,response.StatusCode);
        Assert.Equal("same-object-icon-map",response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store",response.Headers.CacheControl.ToString());
        using var bitmap=SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.Equal(width,bitmap.Width);
        Assert.Equal(height,bitmap.Height);
        Assert.Equal((byte)0,bitmap.GetPixel(0,0).Alpha);
        Assert.True(bitmap.GetPixel(width/2,height-1).Alpha>0);
    }

    [Theory]
    [InlineData("SW")]
    [InlineData("SE")]
    public async Task VillaIgualdad_UsesOwnIconAtMapScale(string direction)
    {
        const string prefix="assets/neighborhoods/neig_neighborhood16/neig_neighborhood16_";
        WriteIcon(prefix+"icon.png",75);
        var response=await Request("/"+prefix+"lv1_"+direction+".png");
        Assert.Equal(200,response.StatusCode);
        Assert.Equal("same-object-icon-map",response.Headers["X-CityVille-Asset"].ToString());
        using var bitmap=SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.Equal(320,bitmap.Width);
        Assert.Equal(394,bitmap.Height);
    }

    [Fact]
    public async Task WaterTower_OriginalResponseHasPriority()
    {
        const string prefix="assets/skyscrapers/sky_water_skyscraper/sky_water_skyscraper_lv1";
        WriteIcon(prefix+"_icon.png",75);
        var response=await Request("/"+prefix+"_SW.png",200);
        Assert.False(response.Headers.ContainsKey("X-CityVille-Asset"));
        Assert.Equal(0,response.Body.Length);
    }

    private void WriteIcon(string relativePath, int size)
    {
        var path = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var bitmap = new SKBitmap(size, size);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        using var paint = new SKPaint { Color = SKColors.Blue };
        canvas.DrawRect(SKRect.Create(8, 8, size - 16, size - 16), paint);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(path, data.ToArray());
    }

    private async Task<HttpResponse> Request(string path, int downstreamStatus = 404, string method = "GET")
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.Method = method;
        context.Response.Body = new MemoryStream();
        var middleware = new FallbackAssetMiddleware(
            ctx => { ctx.Response.StatusCode = downstreamStatus; return Task.CompletedTask; },
            new TestEnvironment { WebRootPath = _root },
            new ConfigurationBuilder().Build(),
            NullLogger<FallbackAssetMiddleware>.Instance);
        await middleware.InvokeAsync(context);
        return context.Response;
    }

    private static void AssertIcon(HttpResponse response, int size)
    {
        using var bitmap = SKBitmap.Decode(((MemoryStream)response.Body).ToArray());
        Assert.NotNull(bitmap);
        Assert.Equal(size, bitmap!.Width);
        Assert.Equal(size, bitmap.Height);
        Assert.Equal((byte)0, bitmap.GetPixel(0, 0).Alpha);
        Assert.True(bitmap.GetPixel(size / 2, size / 2).Alpha > 0);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "AssetRecoveryTests";
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }

    private const string WhaleAtlasFolder = "assets/decorations/deco_whale_rescue_mama/";
    private const string WhaleAtlasRequested = WhaleAtlasFolder + "deco_whale_rescue_mama_sad_anim_SE__24_130x94.png";
    private const string WhaleAtlasAlternate = WhaleAtlasFolder + "deco_whale_rescue_mama_sad_anim_SE_24_130x94.png";

    private byte[] WriteWhaleAtlas(string relativePath, int width, int height)
    {
        var path = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.Blue);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        var bytes = data.ToArray();
        File.WriteAllBytes(path, bytes);
        return bytes;
    }

    [Fact]
    public async Task WhaleAtlas_SpellingCandidatePreservesBytes()
    {
        var bytes = WriteWhaleAtlas(WhaleAtlasAlternate, 780, 376);
        var response = await Request("/" + WhaleAtlasRequested);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("same-atlas-spelling-candidate", response.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store", response.Headers.CacheControl.ToString());
        Assert.Equal(bytes, ((MemoryStream)response.Body).ToArray());
    }

    [Fact]
    public async Task WhaleAtlas_HeadHasLengthWithoutBody()
    {
        var bytes = WriteWhaleAtlas(WhaleAtlasAlternate, 780, 376);
        var response = await Request("/" + WhaleAtlasRequested, method: HttpMethods.Head);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal((long?)bytes.Length, response.ContentLength);
        Assert.Equal(0, response.Body.Length);
    }

    [Theory]
    [InlineData(779, 376)]
    [InlineData(780, 94)]
    [InlineData(75, 75)]
    public async Task WhaleAtlas_RejectsIncompatibleGrid(int width,int height)
    {
        WriteWhaleAtlas(WhaleAtlasAlternate, width, height);
        var response = await Request("/" + WhaleAtlasRequested);
        Assert.Equal(404, response.StatusCode);
    }

    [Fact]
    public async Task WhaleAtlas_RejectsWrongOrientation()
    {
        WriteWhaleAtlas(WhaleAtlasFolder + "deco_whale_rescue_mama_sad_anim_SW_24_130x94.png", 780, 376);
        var response = await Request("/" + WhaleAtlasRequested);
        Assert.Equal(404, response.StatusCode);
    }

    [Fact]
    public async Task WhaleAtlas_RejectsWrongStage()
    {
        WriteWhaleAtlas(WhaleAtlasFolder + "deco_whale_rescue_mama_trapped_anim_SE_24_130x104.png", 780, 416);
        var response = await Request("/" + WhaleAtlasRequested);
        Assert.Equal(404, response.StatusCode);
    }

    [Fact]
    public async Task WhaleAtlas_RejectsTruncatedCandidate()
    {
        var bytes = WriteWhaleAtlas(WhaleAtlasAlternate, 780, 376);
        File.WriteAllBytes(Path.Combine(_root, WhaleAtlasAlternate), bytes[..12]);
        var response = await Request("/" + WhaleAtlasRequested);
        Assert.Equal(404, response.StatusCode);
    }

    [Fact]
    public async Task WhaleAtlas_OriginalHasPriority()
    {
        WriteWhaleAtlas(WhaleAtlasAlternate, 780, 376);
        var response = await Request("/" + WhaleAtlasRequested, 200);
        Assert.False(response.Headers.ContainsKey("X-CityVille-Asset"));
        Assert.Equal(0, response.Body.Length);
    }
}
