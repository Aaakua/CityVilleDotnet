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
    [InlineData("/assets/ships/ship_freighter/ship_freighter_NW.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_NW.png",116,90)]
    [InlineData("/assets/ships/ship_freighter/ship_freighter_NE.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_NE.png",116,90)]
    [InlineData("/assets/ships/ship_freighter/ship_freighter_SE.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_SE.png",116,90)]
    [InlineData("/assets/ships/ship_freighter/ship_freighter_SW.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_SW.png",116,90)]
    [InlineData("/assets/ships/ship_freighter/ship_freighter_N.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_N.png",116,90)]
    [InlineData("/assets/ships/ship_freighter/ship_freighter_E.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_E.png",116,90)]
    [InlineData("/assets/ships/ship_freighter/ship_freighter_S.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_S.png",116,90)]
    [InlineData("/assets/ships/ship_freighter/ship_freighter_W.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_W.png",116,90)]
    [InlineData("/assets/ships/ship_freighter/ship_freighter_NNW.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_NNW.png",116,90)]
    [InlineData("/assets/ships/ship_freighter/ship_freighter_SSE.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_SSE.png",116,90)]
    [InlineData("/assets/ships/ship_freighter/ship_freighter_SSW.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_SSW.png",116,90)]
    [InlineData("/assets/ships/ship_freighter/ship_freighter_NWW.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_NWW.png",116,90)]
    [InlineData("/assets/ships/ship_freighter/ship_freighter_SEE.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_SEE.png",116,90)]
    [InlineData("/assets/ships/ship_freighter/ship_freighter_SWW.png","/assets/goods/goods_ships/ship_frieghter/ship_freighter_SWW.png",116,90)]
    [InlineData("/assets/wonders/won_mt_everest/won_mt_everest_SW.png","/assets/landmarks/won_mt_everest/won_mt_everest_SW.png",342,318)]
    [InlineData("/assets/wonders/won_mt_everest/won_mt_everest_SE.png","/assets/landmarks/won_mt_everest/won_mt_everest_SE.png",318,318)]
    [InlineData("/assets/wonders/won_hill_of_gems/won_hill_of_gems_SW.png","/assets/landmarks/won_hill_of_gems/won_hill_of_gems_SW.png",346,314)]
    [InlineData("/assets/wonders/won_hill_of_gems/won_hill_of_gems_SE.png","/assets/landmarks/won_hill_of_gems/won_hill_of_gems_SE.png",354,314)]
    [InlineData("/assets/wonders/grand_central/won_centralstation_SW.png","/assets/landmarks/grand_central/won_centralstation_SW.png",368,262)]
    [InlineData("/assets/wonders/grand_central/won_centralstation_SE.png","/assets/landmarks/grand_central/won_centralstation_SE.png",368,262)]
    [InlineData("/assets/wonders/forbidden_city/won_forbidden_city_SW.png","/assets/landmarks/forbidden_city/won_forbidden_city_SW.png",323,242)]
    [InlineData("/assets/wonders/forbidden_city/won_forbidden_city_SE.png","/assets/landmarks/forbidden_city/won_forbidden_city_SE.png",314,236)]
    [InlineData("/assets/wonders/sydney_opera/won_operahouse_SW.png","/assets/landmarks/sydney_opera/won_operahouse_SW.png",330,248)]
    [InlineData("/assets/wonders/sydney_opera/won_operahouse_SE.png","/assets/landmarks/sydney_opera/won_operahouse_SE.png",336,248)]
    [InlineData("/assets/wonders/wonder_great_pyramid/wonder_great_pyramid_SW.png","/assets/landmarks/wonder_great_pyramid/wonder_great_pyramid_SW.png",257,160)]
    [InlineData("/assets/airports/air_pavement/air_pavement_SW.png","/assets/airports/JetlinerC/air_pavement_SW.png",104,94)]
    [InlineData("/assets/downtown/trucking/dtwn_truckingcenter_buildstate/dwtn_truckingcenter_buildstate2_SW.png","/assets/downtown/trucking/dtwn_truckingcenter/dwtn_truckingcenter_buildstate2_SW.png",435,374)]
    [InlineData("/assets/doobers/ticket_booth/viral_red_envelope_64x64.png","/assets/municipals/mun_material_icons/viral_red_envelope_64x64.png",64,64)]
    [InlineData("/assets/feed_virals/qf_districts/viral_parking_meter_64x64.png","/assets/municipals/mun_material_icons/governorcenter/viral_parking_meter_64x64.png",64,64)]
    [InlineData("/assets/summerAdventure/Virals/viral_beach_ball_64x64.png","/assets/missions/viral_beach_ball_64x64.png",64,64)]
    [InlineData("/assets/feed_virals/city_at_night/viral_disco_ball_64x64.png","/assets/missions/viral_disco_ball_64x64.png",64,64)]
    [InlineData("/assets/tool/newYearsResolution_water_cooler/viral_water_cooler_64x64.png","/assets/municipals/mun_material_icons/viral_water_cooler_64x64.png",64,64)]
    [InlineData("/assets/municipals/mun_material_icons/viral_water_cooler_75x75.png","/assets/tool/newYearsResolution_water_cooler/viral_water_cooler_75x75.png",75,75)]
    [InlineData("/assets/npcs/car_bigdeltruck/car_bigdeltruck_N.png","/assets/NPC/Car_bigdeltruck/car_bigdeltruck_N.png",57,50)]
    [InlineData("/assets/npcs/car_bigdeltruck/car_bigdeltruck_NE.png","/assets/NPC/Car_bigdeltruck/car_bigdeltruck_NE.png",57,47)]
    [InlineData("/assets/npcs/car_bigdeltruck/car_bigdeltruck_NEE.png","/assets/NPC/Car_bigdeltruck/car_bigdeltruck_NEE.png",57,50)]
    [InlineData("/assets/npcs/car_bigdeltruck/car_bigdeltruck_NNE.png","/assets/NPC/Car_bigdeltruck/car_bigdeltruck_NNE.png",57,50)]
    [InlineData("/assets/npcs/car_bigdeltruck/car_bigdeltruck_NNW.png","/assets/NPC/Car_bigdeltruck/car_bigdeltruck_NNW.png",57,50)]
    [InlineData("/assets/npcs/car_bigdeltruck/car_bigdeltruck_NW.png","/assets/NPC/Car_bigdeltruck/car_bigdeltruck_NW.png",57,48)]
    [InlineData("/assets/npcs/car_bigdeltruck/car_bigdeltruck_NWW.png","/assets/NPC/Car_bigdeltruck/car_bigdeltruck_NWW.png",57,50)]
    [InlineData("/assets/npcs/car_bigdeltruck/car_bigdeltruck_SEE.png","/assets/NPC/Car_bigdeltruck/car_bigdeltruck_SEE.png",57,50)]
    [InlineData("/assets/npcs/car_bigdeltruck/car_bigdeltruck_SSE.png","/assets/NPC/Car_bigdeltruck/car_bigdeltruck_SSE.png",57,50)]
    [InlineData("/assets/npcs/car_bigdeltruck/car_bigdeltruck_SSW.png","/assets/NPC/Car_bigdeltruck/car_bigdeltruck_SSW.png",57,50)]
    [InlineData("/assets/npcs/car_bigdeltruck/car_bigdeltruck_SW.png","/assets/NPC/Car_bigdeltruck/car_bigdeltruck_SW.png",57,49)]
    [InlineData("/assets/npcs/car_bigdeltruck/car_bigdeltruck_W.png","/assets/NPC/Car_bigdeltruck/car_bigdeltruck_W.png",57,50)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_E.png","/assets/NPC/Car_rustytruck/car_rustytruck_E.png",48,35)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_N.png","/assets/NPC/Car_rustytruck/car_rustytruck_N.png",48,35)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_NE.png","/assets/NPC/Car_rustytruck/car_rustytruck_NE.png",48,35)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_NEE.png","/assets/NPC/Car_rustytruck/car_rustytruck_NEE.png",48,35)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_NNE.png","/assets/NPC/Car_rustytruck/car_rustytruck_NNE.png",48,35)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_NNW.png","/assets/NPC/Car_rustytruck/car_rustytruck_NNW.png",48,35)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_NW.png","/assets/NPC/Car_rustytruck/car_rustytruck_NW.png",49,35)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_NWW.png","/assets/NPC/Car_rustytruck/car_rustytruck_NWW.png",48,35)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_S.png","/assets/NPC/Car_rustytruck/car_rustytruck_S.png",48,35)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_SE.png","/assets/NPC/Car_rustytruck/car_rustytruck_SE.png",48,33)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_SEE.png","/assets/NPC/Car_rustytruck/car_rustytruck_SEE.png",48,35)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_SSE.png","/assets/NPC/Car_rustytruck/car_rustytruck_SSE.png",48,33)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_SSW.png","/assets/NPC/Car_rustytruck/car_rustytruck_SSW.png",48,35)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_SW.png","/assets/NPC/Car_rustytruck/car_rustytruck_SW.png",48,34)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_SWW.png","/assets/NPC/Car_rustytruck/car_rustytruck_SWW.png",48,35)]
    [InlineData("/assets/npcs/car_rustytruck/car_rustytruck_W.png","/assets/NPC/Car_rustytruck/car_rustytruck_W.png",48,35)]
    [InlineData("/assets/airportUpgrades/content/mun_russia_ballet/mun_russia_ballet_SE.png","/assets/municipals/mun_russia_ballet/mun_russia_ballet_SE.png",179,148)]
    [InlineData("/assets/airportUpgrades/content/mun_russia_ballet/mun_russia_ballet_SW.png","/assets/municipals/mun_russia_ballet/mun_russia_ballet_SW.png",196,148)]
    [InlineData("/assets/holiday/LakeHoliday/deco_carolers/SE_people_dog_45_98x72.png","/assets/decorations/deco_carolers/SE_people_dog_45_98x72.png",686,504)]
    [InlineData("/assets/holiday/LakeHoliday/deco_carolers/SW_people_dog_45_98x72.png","/assets/decorations/deco_carolers/SW_people_dog_45_98x72.png",686,504)]
    [InlineData("/assets/holiday/LakeHoliday/deco_super_snow_fort/deco_super_snow_fort_SW.png","/assets/decorations/deco_super_snow_fort/deco_super_snow_fort_SW.png",106,165)]
    [InlineData("/assets/holiday/LakeHoliday/deco_tree_shoppers/deco_tree_shoppers_teaser_SE.png","/assets/decorations/deco_tree_shoppers/deco_tree_shoppers_teaser_SE.png",94,100)]
    [InlineData("/assets/holiday/LakeHoliday/deco_tree_shoppers/deco_tree_shoppers_teaser_SW.png","/assets/decorations/deco_tree_shoppers/deco_tree_shoppers_teaser_SW.png",94,100)]
    [InlineData("/assets/holiday/LakeHoliday/deco_tree_shoppers/SE_deco_tree_shoppers_teaser_anim_45_74x46.png","/assets/decorations/deco_tree_shoppers/SE_deco_tree_shoppers_teaser_anim_45_74x46.png",518,322)]
    [InlineData("/assets/holiday/LakeHoliday/deco_tree_shoppers/SW_deco_tree_shoppers_teaser_anim_45_74x46.png","/assets/decorations/deco_tree_shoppers/SW_deco_tree_shoppers_teaser_anim_45_74x46.png",518,322)]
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
