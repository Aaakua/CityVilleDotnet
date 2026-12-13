using CityVilleDotnet.Api.Middleware;
using SkiaSharp;

namespace CityVilleDotnet.Test.Integration;

public sealed class AuditedArchiveAliasTests : IDisposable
{
    private readonly string root=Path.Combine(Path.GetTempPath(),"cv-alias-"+Guid.NewGuid().ToString("N"));
    public AuditedArchiveAliasTests()=>Directory.CreateDirectory(root);
    public void Dispose()=>Directory.Delete(root,true);
    [Theory]
    [InlineData("/assets/businesses/bus_metro_insurance/bus_metro_insurance_SE.png","/assets/businesses/bus_metro_insurance/bus_metro_insurance _SE.png",152,176)]
    [InlineData("/assets/businesses/bus_metro_insurance/bus_metro_insurance_SW.png","/assets/businesses/bus_metro_insurance/bus_metro_insurance _SW.png",151,176)]
    [InlineData("/assets/decorations/deco_valentine_tree_B/deco_valentine_tree_B_SE.png","/assets/decorations/deco_valentine_tree_B/deco_valentine_tree_B__SE.png",117,96)]
    [InlineData("/assets/decorations/deco_valentine_tree_B/deco_valentine_tree_B_SW.png","/assets/decorations/deco_valentine_tree_B/deco_valentine_tree_B__SW.png",114,97)]
    [InlineData("/assets/downtown/pbusinesses/dtwn_bus_real-estate-office/dtwn_bus_real-estate-office_SE.png","/assets/downtown/pbusinesses/dtwn_bus_real-estate-office/dtwn_bus_real_estate_office_SE.png",212,226)]
    [InlineData("/assets/downtown/pbusinesses/dtwn_bus_real-estate-office/dtwn_bus_real-estate-office_SW.png","/assets/downtown/pbusinesses/dtwn_bus_real-estate-office/dtwn_bus_real_estate_office_SW.png",208,226)]
    [InlineData("/assets/municipals/mun_material_icons/viral_bowtie_64x64.png","/assets/municipals/mun_material_icons/viral_bow_tie_64x64.png",64,64)]
    [InlineData("/assets/municipals/mun_metro_symphonyhall/mun_metro_symphonyhall_SE.png","/assets/municipals/mun_metro_symphonyhall/mun_metro_symphonyhall _SE.png",245,211)]
    [InlineData("/assets/municipals/mun_metro_symphonyhall/mun_metro_symphonyhall_SW.png","/assets/municipals/mun_metro_symphonyhall/mun_metro_symphonyhall _SW.png",258,210)]
    [InlineData("/assets/municipals/mun_spaceSaver_neighborhood/mun_spaceSaver_neighborhood_s4_SE.png","/assets/municipals/mun_spaceSaver_neighborhood/mun_spaceSaver_neighborhood_s4__SE.png",416,424)]
    [InlineData("/assets/NPC/NPC_lake/roller_skates/Roller_blader_man/texture/NPC_m_tex_roller_blader_1.png","/assets/downtown/NPC/NPC_peeps/Roller_blader_man/texture/NPC_m_tex_roller_blader_1.png",128,128)]
    [InlineData("/assets/NPC/NPC_lake/roller_skates/Roller_blader_man/texture/NPC_m_tex_roller_blader_2.png","/assets/downtown/NPC/NPC_peeps/Roller_blader_man/texture/NPC_m_tex_roller_blader_2.png",128,128)]
    [InlineData("/assets/NPC/deco_biplane/deco_biplane_anim_SW_8_278x166.png","/assets/decorations/deco_biplane/deco_biplane_anim_SW_8_278x166.png",834,498)]
    [InlineData("/assets/NPC/deco_biplane/deco_biplane_shadow.png","/assets/decorations/deco_biplane/deco_biplane_shadow.png",640,480)]
    [InlineData("/assets/airportUpgrades/content/bus_spa/bus_spa_SW.png","/assets/businesses/bus_spa/bus_spa_SW.png",216,128)]
    [InlineData("/assets/decorations/deco_russia_flag/deco_russia_flag_ALL.png","/assets/decorations/deco_russia_flag/deco_russia_flag/deco_russia_flag_ALL.png",59,104)]
    [InlineData("/assets/residences/res_russia_estate/res_russia_estate_NE.png","/assets/airportUpgrades/content/res_russia_estate/res_russia_estate_NE.png",213,150)]
    [InlineData("/assets/residences/res_russia_estate/res_russia_estate_NW.png","/assets/airportUpgrades/content/res_russia_estate/res_russia_estate_NW.png",212,150)]
    [InlineData("/assets/residences/res_russia_estate/res_russia_estate_SE.png","/assets/airportUpgrades/content/res_russia_estate/res_russia_estate_SE.png",210,151)]
    [InlineData("/assets/residences/res_tikimansion/res_tikimansion_NE.png","/assets/airportUpgrades/content/res_tikimansion/res_tikimansion_NE.png",203,135)]
    [InlineData("/assets/residences/res_tikimansion/res_tikimansion_NW.png","/assets/airportUpgrades/content/res_tikimansion/res_tikimansion_NW.png",198,148)]
    [InlineData("/assets/residences/res_tikimansion/res_tikimansion_SE.png","/assets/airportUpgrades/content/res_tikimansion/res_tikimansion_SE.png",185,130)]
    [InlineData("/assets/residences/res_winter11_smallholidayhouse/res_winter11_smallholidayhouse_SE.png","/assets/WorldTallest/res_winter11_smallholidayhouse/res_winter11_smallholidayhouse_SE.png",130,127)]
    [InlineData("/assets/residences/res_winter11_smallholidayhouse/res_winter11_smallholidayhouse_SW.png","/assets/WorldTallest/res_winter11_smallholidayhouse/res_winter11_smallholidayhouse_SW.png",160,128)]
    public void ResolvesOnlyAuditedDonorWithMatchingGeometry(string request,string donor,int width,int height)
    {
        var path=Path.Combine(root,donor.TrimStart('/'));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        Assert.Null(AuditedArchiveAliases.Find(root,request));
        using(var bitmap=new SKBitmap(width,height))
        using(var image=SKImage.FromBitmap(bitmap))
        using(var bytes=image.Encode(SKEncodedImageFormat.Png,100))
            File.WriteAllBytes(path,bytes.ToArray());
        Assert.Equal(path,AuditedArchiveAliases.Find(root,request));
        Assert.Null(AuditedArchiveAliases.Find(root,request.Replace(".png","_unknown.png")));
        File.WriteAllBytes(path,[1,2,3]);
        Assert.Null(AuditedArchiveAliases.Find(root,request));
    }
}
