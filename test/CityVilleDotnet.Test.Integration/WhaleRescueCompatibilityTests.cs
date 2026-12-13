using CityVilleDotnet.Api.Data;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings.GameSettings;
using SkiaSharp;

namespace CityVilleDotnet.Test.Integration;

public sealed class WhaleRescueCompatibilityTests
{
    private static byte[] Atlas(int width, int height)
    {
        using var bitmap=new SKBitmap(width,height);
        using var canvas=new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        using var paint=new SKPaint { Color=SKColors.Blue };
        for(int y=0;y+48<=height;y+=48)
            for(int x=0;x+68<=width;x+=68)
                canvas.DrawRect(SKRect.Create(x+5,y+8,12,15),paint);
        using var image=SKImage.FromBitmap(bitmap);
        using var data=image.Encode(SKEncodedImageFormat.Png,100);
        return data.ToArray();
    }

    [Theory]
    [InlineData("trapped_anim_SW_24_130x104.png",130,104,24,false)]
    [InlineData("trapped_anim_SE_24_130x104.png",130,104,24,true)]
    [InlineData("sad_anim_SW_24_130x94.png",130,94,24,false)]
    [InlineData("sad_anim_SE__24_130x94.png",130,94,24,true)]
    [InlineData("happy_anim_SW_48_102x86.png",102,86,48,false)]
    [InlineData("happy_anim_SE_48_102x86.png",102,86,48,true)]
    public void ReconstructsSixMotherGrids(string suffix,int w,int h,int frames,bool east)
    {
        var spec=WhaleAtlasFallback.Find(WhaleAtlasFallback.MamaFolder+"deco_whale_rescue_mama_"+suffix);
        Assert.NotNull(spec);
        Assert.Equal(new WhaleAtlasFallback.Spec(w,h,frames,east),spec);
        var result=WhaleAtlasFallback.AdaptBaby(Atlas(408,240),spec!,false);
        Assert.NotNull(result);
        Assert.True(WhaleAtlasFallback.IsCompatible(result!,spec!));
        using var bitmap=SKBitmap.Decode(result);
        Assert.Equal(frames,bitmap.Width/w*(bitmap.Height/h));
        Assert.Equal((byte)0,bitmap.GetPixel(0,0).Alpha);
    }

    [Fact]
    public void BabyOrientationMirrorsEachFrameRatherThanWholeSheet()
    {
        var spec=WhaleAtlasFallback.Find(WhaleAtlasFallback.BabySe)!;
        var result=WhaleAtlasFallback.AdaptBaby(Atlas(408,240),spec,false);
        using var bitmap=SKBitmap.Decode(result);
        Assert.Equal((byte)0,bitmap.GetPixel(8,12).Alpha);
        Assert.True(bitmap.GetPixel(59,12).Alpha>0);
        Assert.True(bitmap.GetPixel(127,12).Alpha>0);
    }

    [Fact]
    public void RejectsMissingFramesAndUnrelatedPaths()
    {
        var spec=WhaleAtlasFallback.Find(WhaleAtlasFallback.BabySe)!;
        Assert.Null(WhaleAtlasFallback.AdaptBaby(Atlas(68,48),spec,false));
        Assert.Null(WhaleAtlasFallback.AdaptBaby(Atlas(407,240),spec,false));
        Assert.Null(WhaleAtlasFallback.AdaptBaby([1,2,3],spec,false));
        Assert.Null(WhaleAtlasFallback.Find("/assets/other/deco_whale_rescue_mama_happy_anim_SW_48_102x86.png"));
    }

    private static GameItem Item(int stage,string material,int amount,string type="rainbowDecoration",string gateType="multigate") =>
        new()
        {
            Name=$"deco_whale_rescue_mama_{stage}",Type=type,
            Commodity=[],MasteryItems=[],
            Gates=new GatesContainer { Gates=[new GatesItem { Name="build",Type=gateType,
                Keys=[new GateKey { Name=material,Amount=amount,RemoveAllOnComplete=true }]}]}
        };

    [Theory]
    [InlineData(1,"material_whalerescue_spyglass",12)]
    [InlineData(2,"material_whalerescue_clippers",16)]
    [InlineData(3,"material_whalerescue_krill",20)]
    [InlineData(4,"material_whalerescue_tuna",24)]
    [InlineData(5,"material_whalerescue_algae",28)]
    [InlineData(6,"material_whalerescue_salve",32)]
    public void DocumentedMultigateMaterialIsInventoryBacked(int stage,string name,int amount)
    {
        var item=Item(stage,name,amount);
        Assert.Equal(stage,item.GetWhaleRescueStage());
        var key=Assert.Single(item.GetInventoryGateKeys("build"));
        Assert.Equal(name,key.Name);
        Assert.Equal(amount,key.Amount);
        Assert.True(key.RemoveAllOnComplete);
        Assert.Empty(item.GetInventoryGateKeys("other"));
    }

    [Fact]
    public void FinalGateCountsWorldBabiesNotInventory()
    {
        var item=Item(7,"Theme_Whale_Rescue_Baby",4);
        Assert.Equal(4,item.GetWhaleRescueBuildKey()!.Amount);
        Assert.Empty(item.GetInventoryGateKeys("build"));
    }

    [Fact]
    public void DoesNotTreatUnknownMultigatesOrWrongAmountsAsInventory()
    {
        Assert.Empty(Item(1,"material_whalerescue_spyglass",11).GetInventoryGateKeys("build"));
        Assert.Empty(Item(1,"something_else",12).GetInventoryGateKeys("build"));
        Assert.Empty(Item(1,"material_whalerescue_spyglass",12,"decoration").GetInventoryGateKeys("build"));
        Assert.Empty(Item(8,"material_whalerescue_spyglass",12).GetInventoryGateKeys("build"));
    }

    [Fact]
    public void MissingWeatherHandlerDoesNotReturnFalseSuccess()
    {
        Assert.Equal((int)GameErrorType.InvalidData,Convert.ToInt32(GatewayService.MissingHandlerResponse("WeatherService")["errorType"]));
        Assert.Equal((int)GameErrorType.NoError,Convert.ToInt32(GatewayService.MissingHandlerResponse("OtherService")["errorType"]));
    }

    [Theory]
    [InlineData(1,"material_whalerescue_spyglass",12)]
    [InlineData(2,"material_whalerescue_clippers",16)]
    [InlineData(3,"material_whalerescue_krill",20)]
    [InlineData(4,"material_whalerescue_tuna",24)]
    [InlineData(5,"material_whalerescue_algae",28)]
    [InlineData(6,"material_whalerescue_salve",32)]
    [InlineData(7,"Theme_Whale_Rescue_Baby",4)]
    public void OriginalNestedGateResolvesOnlyItsDeclaredMaterialOrWorldKey(int stage,string name,int amount)
    {
        var item=Item(stage,name,amount);
        var build=item.GetGates()[0];
        build.Keys.Clear();
        var subName=stage==7?"upgrade_aoe":"pre_upgrade";
        build.GateReferences=[new GateKey{Name="time_unlock",Amount=1},new GateKey{Name=subName,Amount=1}];
        item.GetGates().Add(new GatesItem{Name="time_unlock",Type="timed",Keys=[]});
        item.GetGates().Add(new GatesItem{Name=subName,Type=stage==7?"aoe":"inventory",
            Keys=[new GateKey{Name=name,Amount=amount,RemoveAllOnComplete=stage<7}]});
        Assert.Equal(name,item.GetWhaleRescueBuildKey()!.Name);
        Assert.Equal(amount,item.GetWhaleRescueBuildKey()!.Amount);
        if(stage==7)Assert.Empty(item.GetInventoryGateKeys("build"));
        else Assert.Equal(name,Assert.Single(item.GetInventoryGateKeys("build")).Name);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("wrong-type")]
    [InlineData("wrong-amount")]
    [InlineData("mixed")]
    public void InvalidNestedWhaleGateIsNotTreatedAsAnInventoryRequirement(string scenario)
    {
        var item=Item(1,"material_whalerescue_spyglass",12);
        var build=item.GetGates()[0];
        build.Keys.Clear();
        build.GateReferences=[new GateKey{Name="time_unlock",Amount=1},new GateKey{Name="pre_upgrade",Amount=1}];
        item.GetGates().Add(new GatesItem{Name="time_unlock",Type="timed",Keys=[]});
        var sub=new GatesItem{Name="pre_upgrade",Type=scenario=="wrong-type"?"crew":"inventory",
            Keys=[new GateKey{Name="material_whalerescue_spyglass",Amount=scenario=="wrong-amount"?11:12}]};
        if(scenario!="missing")item.GetGates().Add(sub);
        if(scenario=="duplicate")item.GetGates().Add(sub);
        if(scenario=="mixed")build.Keys.Add(new GateKey{Name="material_whalerescue_spyglass",Amount=12});
        Assert.Null(item.GetWhaleRescueBuildKey());
        Assert.Empty(item.GetInventoryGateKeys("build"));
    }

    [Theory]
    [InlineData("valid",true)]
    [InlineData("missing-root",true)]
    [InlineData("missing-child",false)]
    [InlineData("duplicate",false)]
    [InlineData("cycle",false)]
    [InlineData("self",false)]
    [InlineData("empty",false)]
    public void UpgradeGateGraphRejectsMalformedRecursiveReferences(string scenario,bool expected)
    {
        var item=Item(1,"material_whalerescue_spyglass",12);
        var gates=item.GetGates();gates.Clear();
        if(scenario!="missing-root")
        {
            var child=scenario=="self"?"root":"child";
            gates.Add(new GatesItem{Name="root",Type="composite",Keys=scenario=="empty"?[]:[new GateKey{Name=child,Amount=1}]});
            if(scenario!="missing-child")
                gates.Add(new GatesItem{Name="child",Type=scenario=="cycle"?"composite":"inventory",
                    Keys=[new GateKey{Name=scenario=="cycle"?"root":"material_whalerescue_spyglass",Amount=12}]});
            if(scenario=="duplicate")gates.Add(new GatesItem{Name="child",Type="inventory",Keys=[]});
        }
        Assert.Equal(expected,item.HasValidUpgradeGateGraph("root"));
    }
}
