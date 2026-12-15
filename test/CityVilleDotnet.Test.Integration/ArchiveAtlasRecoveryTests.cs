using CityVilleDotnet.Api.Data;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;
using System.Xml.Linq;

namespace CityVilleDotnet.Test.Integration;

public sealed class ArchiveAtlasRecoveryTests:IDisposable
{
    private readonly string root=Path.Combine(Path.GetTempPath(),"cv-atlas-"+Guid.NewGuid().ToString("N"));
    public ArchiveAtlasRecoveryTests()=>Directory.CreateDirectory(Path.Combine(root,"assets"));
    public void Dispose()=>Directory.Delete(root,true);
    private void Png(string path,int w,int h)
    {
        path=Path.Combine(root,path);Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var bitmap=new SKBitmap(w,h);bitmap.Erase(SKColors.Blue);
        using var image=SKImage.FromBitmap(bitmap);using var bytes=image.Encode(SKEncodedImageFormat.Png,100);
        File.WriteAllBytes(path,bytes.ToArray());
    }
    [Theory]
    [InlineData(35, false, true)]
    [InlineData(34, false, false)]
    [InlineData(35, true, false)]
    public void TicketBooth_RequiresAllFramesAndMissingTarget(int h, bool restored, bool paired)
    {
        const string folder = "assets/municipals/mun_ticketbooth/";
        const string prefix = folder + "mun_booth_level3_";
        Png(prefix + "SW.png", 111, 78);
        Png(prefix + "lights_SW.png", 160, h);
        Png(prefix + "SW_Anim.png", 208, 96);
        Png(folder + "clown_teaser_anim_45x101.png", 225, 505);
        if (restored) Png(prefix + "SE.png", 104, 78);
        var xml = $"""
            <settings><items><item name="mun_carnivalticketbooth_3" level="3">
            <image name="static" direction="SW" width="111">
              <image type="building" url="{prefix}SW.png"/>
              <image className="AnimatedBitmap" numFrames="12" frameWidth="52.0" frameHeight="32.0"><asset url="{prefix}SW_Anim.png"/></image>
              <image className="AnimatedBitmap" numFrames="2" frameWidth="80" frameHeight="36"><asset url="{prefix}lights_SW_80x36.png"/></image>
              <image className="AnimatedBitmap" numFrames="24" frameWidth="45" frameHeight="101"><asset url="{folder}clown_teaser_anim_45x101.png"/></image>
            </image>
            <image name="static" direction="SE" width="104">
              <image type="building" url="{prefix}SE.png"/>
              <image className="AnimatedBitmap"><asset url="{prefix}SE_Anim_52x34.png"/></image>
              <image className="AnimatedBitmap"><asset url="{prefix}lights_SE.png"/></image>
              <image className="AnimatedBitmap"><asset url="{folder}clown_teaser_anim_45x101.png"/></image>
            </image>
            </item></items></settings>
            """;
        var obj = Build(xml).Descendants("item").Single();
        var se = obj.Elements("image").Single(e => (string?)e.Attribute("direction") == "SE");
        Assert.Equal("3", (string?)obj.Attribute("level"));
        Assert.Equal(paired ? "111" : "104", (string?)se.Attribute("width"));
        Assert.Equal(prefix + (paired ? "SW" : "SE") + ".png", (string?)se.Element("image")!.Attribute("url"));
        var lights = obj.Elements("image").First().Elements("image").ElementAt(2);
        Assert.Equal(h == 35 ? "35" : "36", (string?)lights.Attribute("frameHeight"));
    }

    private XDocument Build(string xml)
    {
        File.WriteAllText(Path.Combine(root,"gameSettings.xml"),xml);
        using var stream=new MemoryStream(CompatibleGameSettings.Build(root,NullLogger.Instance));return XDocument.Load(stream);
    }
    [Theory]
    [InlineData("assets/NPC/NPC_lumberjack/NE_lumber_walk_sprite31x36_31x36.png","assets/NPC/NPC_lumberjack/NE_lumber_walk_sprite31x36.png",24,31,36,155,180)]
    [InlineData("assets/businesses/bus_advancedskihill/bus_advancedskihill_SE_animB_14_174x220.png","assets/businesses/bus_advancedskihill/bus_advancedskihill_SE_animB_174x220.png",14,174,220,1392,1760)]
    [InlineData("assets/businesses/bus_advancedskihill/bus_advancedskihill_SE_animA_7_264x232.png","assets/businesses/bus_advancedskihill/bus_advancedskihill_SE_animA_264x232.png",7,264,232,2112,1624)]
    [InlineData("assets/municipals/mun_soccerstadium/mun_soccerstadium_anim_flash_SW_8_268x92.png","assets/municipals/mun_soccerstadium/mun_soccerstadium_anim_flash_SW_268x92.png",8,268,92,1608,460)]
    [InlineData("assets/municipals/mun_soccerstadium/mun_soccerstadium_anim_flash_SE_8_268x92.png","assets/municipals/mun_soccerstadium/mun_soccerstadium_anim_flash_SE_268x92.png",8,268,92,1608,460)]
    [InlineData("assets/municipals/mun_birdsanctuary/SW_deco_birdsanctuary02_anim_15_176x140.png","assets/municipals/mun_birdsanctuary/SW_deco_birdsanctuary02_anim_30_176x140.png",15,176,140,1056,700)]
    public void ExactAtlasPreservesFrameGeometry(string requested,string donor,int frames,int fw,int fh,int w,int h)
    {
        Png(donor,w,h);
        var xml=$"<settings><items><item name='test'><image name='static'><image className='AnimatedBitmap' numFrames='{frames}' frameWidth='{fw}' frameHeight='{fh}' fps='9'><asset name='base' url='{requested}'/></image></image></item></items></settings>";
        var layer=Build(xml).Descendants("image").Single(i=>i.Attribute("className")!=null);
        Assert.Equal(donor,(string?)layer.Element("asset")?.Attribute("url"));
        Assert.Equal(frames.ToString(),(string?)layer.Attribute("numFrames"));
        Assert.Equal("9",(string?)layer.Attribute("fps"));
        Png(requested,w,h);
        Assert.Equal(requested,(string?)Build(xml).Descendants("asset").Single().Attribute("url"));
    }
    [Theory]
    [InlineData("theater_amphitheater_3","SW")]
    [InlineData("theater_amphitheater_4","SE")]
    public void AmphitheaterUsesStaticCompositeOnlyWhenAllOriginalLayersMissing(string name,string angle)
    {
        const string folder="assets/municipals/mun_amphitheater/";
        const string donor=folder+"amp_mun_amphitheater_stage_3_upgrade_SW.png";
        Png(donor,319,227);
        var original=folder+"amp_mun_amphitheater_stage3_"+angle+".png";
        var xml=$"<settings><items><item name='{name}'><image name='planted' phase='train_band_concert' direction='{angle}' width='270' height='227'><image type='building' url='{original}'/><image className='AnimatedBitmap'><asset url='{folder}concert_contracts/missing.png'/></image></image></item></items></settings>";
        var group=Build(xml).Descendants("item").Single().Element("image")!;
        Assert.Equal("train_band_concert",(string?)group.Attribute("phase"));
        Assert.Equal(angle,(string?)group.Attribute("direction"));
        Assert.Equal(donor,(string?)Assert.Single(group.Elements()).Attribute("url"));
        Png(original,270,227);
        Assert.Equal(2,Build(xml).Descendants("item").Single().Element("image")!.Elements().Count());
    }
}
