using System.Text;
using CityVilleDotnet.Api.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.Mvc.RazorPages;
using CityVilleDotnet.Api.Pages;

namespace CityVilleDotnet.Test.Integration;

public sealed class CompatibleSettingsSnapshotTests
{
    private static CompatibleSettingsSnapshot Snapshot(string xml) => new(Encoding.UTF8.GetBytes(xml));

    private static DefaultHttpContext Context()
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("localhost", 5221);
        context.Request.PathBase = "/city";
        return context;
    }

    [Fact]
    public void SameBytesHaveStableVersion()
    {
        Assert.Equal(Snapshot("<settings/>").Version, Snapshot("<settings/>").Version);
    }

    [Fact]
    public void DifferentXmlChangesUrl()
    {
        var request = Context().Request;
        Assert.NotEqual(Snapshot("<settings/>").Url(request), Snapshot("<settings><image/></settings>").Url(request));
    }

    [Fact]
    public void SnapshotDoesNotDependOnMutableCallerBuffer()
    {
        var bytes = Encoding.UTF8.GetBytes("<settings/>");
        var snapshot = new CompatibleSettingsSnapshot(bytes);
        bytes[0] = 0;
        Assert.Equal(Snapshot("<settings/>").Version, snapshot.Version);
    }

    [Fact]
    public void ResponseDisablesCaching()
    {
        var context = Context();
        var result = Snapshot("<settings/>").Response(context);
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
        Assert.IsAssignableFrom<IContentTypeHttpResult>(result);
        Assert.Equal("application/xml", ((IContentTypeHttpResult)result).ContentType);
    }

    [Fact]
    public void GamePageUsesSnapshotVersionAndPreservesAlternateRevision()
    {
        var snapshot = Snapshot("<settings/>");
        var context = Context();
        var page = new GameModel(null!, null!, new ConfigurationBuilder().Build(), new TestEnvironment(), snapshot)
        {
            PageContext = new PageContext { HttpContext = context }
        };
        var vars = page.BuildFlashVars();
        Assert.Contains("game_config_url=" + snapshot.Url(context.Request), vars);
        Assert.Contains("swfLocation=Game.2012.swf", vars);
        context.Request.QueryString = new QueryString("?rev=26346");
        var alternate = page.BuildFlashVars();
        Assert.Contains("game_config_url=http://localhost:5221/city/gameSettings_rev26346.xml", alternate);
        Assert.DoesNotContain("gameSettings.compat.xml", alternate);
    }

    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Test";
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
