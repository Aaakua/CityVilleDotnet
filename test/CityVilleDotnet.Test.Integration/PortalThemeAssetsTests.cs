using System.Text;
using CityVilleDotnet.Api.Data;
using Microsoft.AspNetCore.Http;

namespace CityVilleDotnet.Test.Integration;

public sealed class PortalThemeAssetsTests
{
    [Theory]
    [InlineData("/js/portal-theme.js", "text/javascript; charset=utf-8", "cityville.portal.theme")]
    [InlineData("/css/portal-theme.css", "text/css; charset=utf-8", "cv-theme-switch")]
    public async Task ApplicationThemeIsServedWithoutPhysicalWwwroot(string path, string mime, string expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();
        Assert.True(await PortalThemeAssets.TryRespondAsync(context));
        Assert.Equal(200, context.Response.StatusCode);
        Assert.Equal(mime, context.Response.ContentType);
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
        var bytes = ((MemoryStream)context.Response.Body).ToArray();
        Assert.Equal((long)bytes.Length, context.Response.ContentLength);
        Assert.Contains(expected, Encoding.UTF8.GetString(bytes));
    }

    [Fact]
    public async Task HeadReturnsHeadersWithoutBody()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Head;
        context.Request.Path = "/js/portal-theme.js";
        context.Response.Body = new MemoryStream();
        Assert.True(await PortalThemeAssets.TryRespondAsync(context));
        Assert.True(context.Response.ContentLength > 0);
        Assert.Equal(0, context.Response.Body.Length);
    }

    [Theory]
    [InlineData("GET", "/assets/original.png")]
    [InlineData("POST", "/js/portal-theme.js")]
    public async Task OtherRequestsRemainUntouched(string method, string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        Assert.False(await PortalThemeAssets.TryRespondAsync(context));
        Assert.Null(context.Response.ContentType);
    }
}
