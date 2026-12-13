using CityVilleDotnet.Api.Data;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;
using System.Xml.Linq;

namespace CityVilleDotnet.Test.Integration;

public sealed class TheaterAtlasCompatibilityTests : IDisposable
{
    private readonly string root=Path.Combine(Path.GetTempPath(),"cv-theater-"+Guid.NewGuid().ToString("N"));
    private const string Folder="assets/municipals/mun_theater/";
    public TheaterAtlasCompatibilityTests(){Directory.CreateDirectory(Path.Combine(root,Folder));}
    public void Dispose()=>Directory.Delete(root,true);
    private void Png(string name,int width,int height)
    {
        using var bitmap=new SKBitmap(width,height);
        bitmap.Erase(SKColors.Blue);
        using var image=SKImage.FromBitmap(bitmap);
        using var data=image.Encode(SKEncodedImageFormat.Png,100);
        File.WriteAllBytes(Path.Combine(root,Folder+name),data.ToArray());
    }
    [Theory]
    [InlineData("mun_theater","SE")]
    [InlineData("mun_theater","SW")]
    [InlineData("mun_theater_2","SE")]
    [InlineData("mun_theater_2","SW")]
    public void RestoresBothOriginalAtlasesWithoutChangingOffsetsOrCycle(string name,string direction)
    {
        Png($"mun_theater_sign_anim_{direction}.png",176,90);
        Png($"mun_theater_spot_anim_{direction}_206x130.png",1236,650);
        var layers=Build(name,direction);
        Assert.Equal(Folder+$"mun_theater_sign_anim_{direction}.png",(string?)layers[0].Element("asset")?.Attribute("url"));
        Assert.Equal("45",(string?)layers[0].Attribute("frameHeight"));
        Assert.Equal("4",(string?)layers[0].Attribute("numFrames"));
        Assert.Equal(Folder+$"mun_theater_spot_anim_{direction}_206x130.png",(string?)layers[1].Element("asset")?.Attribute("url"));
        Assert.Equal("30",(string?)layers[1].Attribute("numFrames"));
        Assert.Equal("18",(string?)layers[1].Attribute("fps"));
        Assert.Equal("-14",(string?)layers[1].Attribute("offsetX"));
    }
    [Fact]
    public void ExistingOriginalAndIncorrectDonorDimensionsRemainUntouched()
    {
        Png("mun_theater_sign_anim_SE_88x46.png",176,92);
        Png("mun_theater_sign_anim_SE.png",176,90);
        Png("mun_theater_spot_anim_SE_206x130.png",206,130);
        var layers=Build("mun_theater","SE");
        Assert.EndsWith("88x46.png",(string?)layers[0].Element("asset")?.Attribute("url"));
        Assert.Equal("46",(string?)layers[0].Attribute("frameHeight"));
        Assert.EndsWith("15_206x130.png",(string?)layers[1].Element("asset")?.Attribute("url"));
        Assert.Equal("15",(string?)layers[1].Attribute("numFrames"));
    }
    private XElement[] Build(string name,string direction)
    {
        File.WriteAllText(Path.Combine(root,"gameSettings.xml"),
            $"<gameSettings><items><item name='{name}'><image name='static'><image className='AnimatedBitmap' numFrames='4' frameWidth='88' frameHeight='46' fps='4.0' offsetX='7'><asset name='base' url='{Folder}mun_theater_sign_anim_{direction}_88x46.png'/></image><image className='AnimatedBitmap' numFrames='15' frameWidth='206.0' frameHeight='130.0' fps='9' offsetX='-14'><asset name='base' url='{Folder}mun_theater_spot_anim_{direction}_15_206x130.png'/></image></image></item></items></gameSettings>");
        using var result=new MemoryStream(CompatibleGameSettings.Build(root,NullLogger.Instance));
        return XDocument.Load(result).Descendants("image").Where(i=>(string?)i.Attribute("className")=="AnimatedBitmap").ToArray();
    }
}
