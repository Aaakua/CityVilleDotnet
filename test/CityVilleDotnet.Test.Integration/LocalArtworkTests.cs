using CityVilleDotnet.Api.Data;
using System.Xml.Linq;
using Xunit;

namespace CityVilleDotnet.Test.Integration;

public class LocalArtworkTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RemoveOnlyUnavailableReviewedEffects(bool present)
    {
        const string atlas = "assets/keys/key_land_hillside/SW_key_hillside_animA_30_66x138.png";
        var doc = XDocument.Parse($"""
            <item><hotspots/><image name="static">
              <image className="AnimatedBitmap"><asset url="{atlas}"/></image>
              <image className="AnimatedBitmap"><asset url="assets/other.png"/></image>
              <image url="assets/keys/key_land_hillside/key_hillside_base_SW.png"/>
            </image></item>
            """);
        LocalArtwork.FilterMissingEffects(doc, present ? [atlas] : []);
        Assert.Equal(present ? 2 : 1, doc.Descendants("asset").Count());
        Assert.Single(doc.Descendants("hotspots"));
        Assert.Contains(doc.Descendants("image"), i => i.Attribute("url") != null);
    }
}
