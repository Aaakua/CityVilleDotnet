using CityVilleDotnet.Api.Pages;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace CityVilleDotnet.Test.Integration;

public sealed class SeasonCatalogLocalTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "cv-catalog-" + Guid.NewGuid().ToString("N"));

    public SeasonCatalogLocalTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "assets", "original"));
        File.WriteAllBytes(Path.Combine(_root, "assets", "original", "House Icon.png"), [1]);
    }

    private SeasonCatalogModel Load(string items, string? query = null)
    {
        File.WriteAllText(Path.Combine(_root,"gameSettings.xml"), "<settings><items>" + items + "</items></settings>");
        var model = new SeasonCatalogModel(new TestEnvironment { WebRootPath = _root });
        model.OnGet(query);
        return model;
    }

    [Fact]
    public void DocumentedItemUsesLocalImageAndHistoricalDescription()
    {
        var item = Assert.Single(Load("<item name='res_NYE2012_house01'><image name='icon' url='assets/Original/house icon.png'/></item>").Rows);
        Assert.True(item.Documented);
        Assert.Contains("dic 2011", item.Label);
        Assert.Contains("Año Nuevo", item.Detail);
        Assert.Equal("/assets/original/House%20Icon.png", item.ImagePath);
    }

    [Fact]
    public void InheritedOriginalImageAndSearchArePreserved()
    {
        var model = Load("<item name='base'><image name='icon' url='assets/original/House Icon.png'/></item><item name='deco_mjballoon' derivesFrom='base'/>", "mjballoon");
        var item = Assert.Single(model.Rows);
        Assert.Equal("/assets/original/House%20Icon.png", item.ImagePath);
        Assert.Contains("nov 2011", item.Label);
    }

    [Theory]
    [InlineData("https://example.invalid/icon.png")]
    [InlineData("//example.invalid/icon.png")]
    [InlineData("assets/../outside.png")]
    [InlineData("assets/%2e%2e/outside.png")]
    [InlineData("assets/missing.png")]
    public void ExternalUnsafeOrMissingImagesAreNotPublished(string url)
    {
        var item = Assert.Single(Load($"<item name='deco_mjballoon'><image name='icon' url='{url}'/></item>").Rows);
        Assert.Null(item.ImagePath);
    }

    [Fact]
    public void XmlDatesRemainDistinctFromHistoricalEvidence()
    {
        var model = Load("<item name='test' buyable='true'><startDate>3/1/2012</startDate><endDate>3/31/2012</endDate></item>");
        var item = Assert.Single(model.Rows);
        Assert.False(item.Documented);
        Assert.Contains("mar 2012 (inicio XML)", item.Label);
        Assert.Null(item.ImagePath);
    }

    public void Dispose() => Directory.Delete(_root,true);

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
