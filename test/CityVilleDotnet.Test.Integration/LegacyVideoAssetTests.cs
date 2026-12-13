using CityVilleDotnet.Api.Middleware;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;

namespace CityVilleDotnet.Test.Integration;

public sealed class LegacyVideoAssetTests : IDisposable
{
    private readonly string root=Path.Combine(Path.GetTempPath(),"cv-video-"+Guid.NewGuid().ToString("N"));
    private static readonly byte[] Bytes=[70,76,86,1,5,0,0,0,9,0,0,0,0,42,43,44];
    public LegacyVideoAssetTests(){Directory.CreateDirectory(Path.Combine(root,"assets","News"));}
    public void Dispose()=>Directory.Delete(root,true);
    private string Write(string name,byte[]? bytes=null)
    {
        var path=Path.Combine(root,"assets","News",name);
        File.WriteAllBytes(path,bytes??Bytes);return path;
    }

    [Theory]
    [InlineData(".FLV","video/x-flv")]
    [InlineData(".f4v","video/mp4")]
    [InlineData(".mp4","video/mp4")]
    [InlineData(".m4v","video/mp4")]
    [InlineData(".webm","video/webm")]
    [InlineData(".mov","video/quicktime")]
    [InlineData(".ogv","video/ogg")]
    public void ExplicitVideoMimeTypesPreserveStaticProvider(string extension,string expected)
    {
        var provider=LegacyVideoAssets.CreateContentTypeProvider();
        Assert.True(provider.TryGetContentType("clip"+extension,out var type));
        Assert.Equal(expected,type);
        Assert.Equal(expected,LegacyVideoAssets.GetContentType("clip"+extension));
        Assert.True(provider.TryGetContentType("x.png",out var png));
        Assert.Equal("image/png",png);
        Assert.Null(LegacyVideoAssets.GetContentType("x.swf"));
    }

    [Fact]
    public async Task CaseRecoveredVideoReturnsOriginalBytesAndRangeSupport()
    {
        Write("Clip.FLV");
        var result=await Request("/assets/news/clip.flv");
        Assert.Equal(200,result.StatusCode);
        Assert.Equal("video/x-flv",result.ContentType);
        Assert.Equal("case-recovered-video",result.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("bytes",result.Headers.AcceptRanges.ToString());
        Assert.Equal("no-store",result.Headers.CacheControl.ToString());
        Assert.Equal(Bytes,((MemoryStream)result.Body).ToArray());
    }

    [Theory]
    [InlineData("bytes=0-2",0,2)]
    [InlineData("bytes=13-",13,15)]
    [InlineData("bytes=-3",13,15)]
    public async Task RecoveredVideoSupportsSingleByteRanges(string range,int start,int end)
    {
        Write("Clip.FLV");
        var result=await Request("/assets/news/clip.flv",range:range);
        Assert.Equal(206,result.StatusCode);
        Assert.Equal($"bytes {start}-{end}/{Bytes.Length}",result.Headers.ContentRange.ToString());
        Assert.Equal(Bytes[start..(end+1)],((MemoryStream)result.Body).ToArray());
    }

    [Fact]
    public async Task UnsatisfiableRangeReturns416()
    {
        Write("Clip.FLV");
        var result=await Request("/assets/news/clip.flv",range:"bytes=999-");
        Assert.Equal(416,result.StatusCode);
        Assert.Equal($"bytes */{Bytes.Length}",result.Headers.ContentRange.ToString());
        Assert.Empty(((MemoryStream)result.Body).ToArray());
    }

    [Fact]
    public async Task HeadReturnsLengthWithoutBody()
    {
        Write("Clip.FLV");
        var result=await Request("/assets/news/clip.flv",method:"HEAD");
        Assert.Equal(200,result.StatusCode);
        Assert.Equal((long)Bytes.Length,result.ContentLength);
        Assert.Empty(((MemoryStream)result.Body).ToArray());
    }

    [Fact]
    public async Task MissingClipIsNotSubstitutedWithOtherVideo()
    {
        Write("Other.FLV");
        File.WriteAllBytes(Path.Combine(root,"assets","default.flv"),Bytes);
        var result=await Request("/assets/news/missing.flv");
        Assert.Equal(404,result.StatusCode);
        Assert.Equal("missing-video",result.Headers["X-CityVille-Asset"].ToString());
        Assert.Equal("no-store",result.Headers.CacheControl.ToString());
        Assert.Empty(((MemoryStream)result.Body).ToArray());
    }

    [Fact]
    public async Task NonAssetVideoIsNotIntercepted()
    {
        var result=await Request("/private/clip.flv");
        Assert.Equal(418,result.StatusCode);
        Assert.False(result.Headers.ContainsKey("X-CityVille-Asset"));
    }

    private async Task<HttpResponse> Request(string path,string method="GET",string? range=null)
    {
        using var services=new ServiceCollection().AddLogging().BuildServiceProvider();
        var ctx=new DefaultHttpContext{RequestServices=services};
        ctx.Request.Path=path;ctx.Request.Method=method;
        if(range is not null)ctx.Request.Headers.Range=range;
        ctx.Response.Body=new MemoryStream();
        var middleware=new FallbackAssetMiddleware(
            c=>{c.Response.StatusCode=418;return Task.CompletedTask;},
            new Env{WebRootPath=root},new ConfigurationBuilder().Build(),
            NullLogger<FallbackAssetMiddleware>.Instance);
        await middleware.InvokeAsync(ctx);
        return ctx.Response;
    }

    private sealed class Env:IWebHostEnvironment
    {
        public string ApplicationName{get;set;}="LegacyVideoAssetTests";
        public string EnvironmentName{get;set;}="Testing";
        public string ContentRootPath{get;set;}="";
        public IFileProvider ContentRootFileProvider{get;set;}=new NullFileProvider();
        public string WebRootPath{get;set;}="";
        public IFileProvider WebRootFileProvider{get;set;}=new NullFileProvider();
    }
}
