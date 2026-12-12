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


    [Theory]
    [InlineData(false, "popups", 1, 1, 3)]
    [InlineData(true, "popups", 0, 0, 3)]
    [InlineData(true, "market", 1, 1, 0)]
    [InlineData(true, "unknown", 1, 1, 3)]
    public void LabExperimentsOnlyChangeExplicitAllowedVariants(bool enabled, string mode, int popups, int idle, int market)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["LabDiagnostics:Enabled"] = enabled.ToString(),
            ["experiments:0:name"] = "cv_disable_startup_popups", ["experiments:0:variant"] = "1",
            ["experiments:1:name"] = "cv_suppress_idle_dialogs", ["experiments:1:variant"] = "1",
            ["experiments:2:name"] = "cv_market_3", ["experiments:2:variant"] = "3",
            ["experiments:3:name"] = "cv_downtown", ["experiments:3:variant"] = "1"
        }).Build();
        var context = Context();
        context.Request.QueryString = new QueryString("?labtest=" + mode);
        var page = new GameModel(null!, null!, config, new TestEnvironment(), Snapshot("<settings/>"))
        {
            PageContext = new PageContext { HttpContext = context }
        };
        Assert.Equal(new[] { popups, idle, market, 1 }, page.Experiments.Select(e => e.Variant).ToArray());
        context.Request.QueryString = QueryString.Empty;
        Assert.Equal(new[] { 1, 1, 3, 1 }, page.Experiments.Select(e => e.Variant).ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OriginalXmlProbeRequiresLabConfiguration(bool enabled)
    {
        var context = Context();
        context.Request.QueryString = new QueryString("?labtest=original");
        var page = new GameModel(null!, null!, new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["LabDiagnostics:Enabled"] = enabled.ToString() }).Build(),
            new TestEnvironment(), Snapshot("<settings/>"))
        {
            PageContext = new PageContext { HttpContext = context }
        };
        Assert.Contains(enabled ? "/gameSettings.xml?v=lab-original" : "/gameSettings.compat.xml?v=", page.BuildFlashVars());
        Assert.Contains("swfLocation=Game.2012.swf", page.BuildFlashVars());
    }


    private const string IntroXml = """
        <gameSettings><guides>
          <guide name="Intro" trigger="NewUser">
            <action name="Function"><function name="trackCounter"/></action>
            <action name="TutorialStart"/>
            <action name="DisplayMask"><mask alpha="0.0" level="bottombar"/></action>
            <action name="WaitForWilderness" percent="50"/>
            <action name="Notify"><notify name="Welcome"/></action>
          </guide>
          <guide name="Other"><action name="WaitForWilderness" percent="50"/></guide>
        </guides><items><item name="original"><cost>100</cost></item></items></gameSettings>
        """;

    [Fact]
    public void WildernessProbeRemovesOnlyExactIntroWait()
    {
        var input = Encoding.UTF8.GetBytes(IntroXml);
        var changed = CompatibleSettingsSnapshot.BuildIntroWildernessProbe(input);
        Assert.NotNull(changed);
        var original = System.Xml.Linq.XDocument.Parse(IntroXml);
        original.Descendants("guide").First().Elements("action")
            .Single(a => (string?)a.Attribute("name") == "WaitForWilderness").Remove();
        using var stream = new MemoryStream(changed!);
        Assert.True(System.Xml.Linq.XNode.DeepEquals(original, System.Xml.Linq.XDocument.Load(stream)));
        Assert.Equal(IntroXml, Encoding.UTF8.GetString(input));
        var snapshot = Snapshot(IntroXml);
        Assert.NotEqual(snapshot.Version, snapshot.IntroWildernessProbe!.Version);
        Assert.Same(snapshot.IntroWildernessProbe, snapshot.IntroWildernessProbe);
    }

    [Theory]
    [InlineData("percent=\"50\"", "percent=\"60\"")]
    [InlineData("name=\"Welcome\"", "name=\"Other\"")]
    [InlineData("trigger=\"NewUser\"", "trigger=\"Other\"")]
    public void WildernessProbeRefusesUnknownIntro(string from, string to)
    {
        Assert.Null(Snapshot(IntroXml.Replace(from, to)).IntroWildernessProbe);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WildernessProbeUrlRequiresLabConfiguration(bool enabled)
    {
        var context = Context();
        context.Request.QueryString = new QueryString("?labtest=wilderness");
        var snapshot = Snapshot(IntroXml);
        var page = new GameModel(null!, null!, new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["LabDiagnostics:Enabled"] = enabled.ToString() }).Build(),
            new TestEnvironment(), snapshot)
        {
            PageContext = new PageContext { HttpContext = context }
        };
        Assert.Contains("game_config_url=" + (enabled ? snapshot.IntroWildernessProbeUrl(context.Request) : snapshot.Url(context.Request)), page.BuildFlashVars());
        context.Request.QueryString = QueryString.Empty;
        Assert.Contains("game_config_url=" + snapshot.Url(context.Request), page.BuildFlashVars());
    }


    [Theory]
    [InlineData(false, true, false, "", false)]
    [InlineData(true, false, false, "", false)]
    [InlineData(true, true, false, "", true)]
    [InlineData(true, true, true, "", false)]
    [InlineData(true, true, false, "baseline", false)]
    [InlineData(true, true, false, "popups", false)]
    public void AutomaticIntroCompatibilityOnlyWhenEnabledAndTerrainMissing(
        bool diagnostics, bool automatic, bool terrainExists, string mode, bool expectProbe)
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            if (terrainExists)
            {
                // Case variants must also preserve the original loading wait.
                var file = Path.Combine(root, "assets", "Wilderness", "WildernessData", "WildernessClientData2.txt");
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file, "original terrain");
            }
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["LabDiagnostics:Enabled"] = diagnostics.ToString(),
                ["LabDiagnostics:AutoIntroWilderness"] = automatic.ToString()
            }).Build();
            var context = Context();
            context.Request.QueryString = mode.Length == 0 ? QueryString.Empty : new QueryString("?labtest=" + mode);
            var snapshot = Snapshot(IntroXml);
            var page = new GameModel(null!, null!, config, new TestEnvironment { WebRootPath = root }, snapshot)
            {
                PageContext = new PageContext { HttpContext = context }
            };
            Assert.Contains("game_config_url=" + (expectProbe ? snapshot.IntroWildernessProbeUrl(context.Request)
                : snapshot.Url(context.Request)), page.BuildFlashVars());
        }
        finally { Directory.Delete(root, true); }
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
