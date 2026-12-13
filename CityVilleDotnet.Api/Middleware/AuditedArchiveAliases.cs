using System.Buffers.Binary;

namespace CityVilleDotnet.Api.Middleware;

// Explicit names and PNG dimensions verified against the surviving 2012 archive.
// No fuzzy search, cross-level substitution or external fetch.
internal static class AuditedArchiveAliases
{
    private static readonly Dictionary<string,(string Path,int Width,int Height)> Rules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/assets/businesses/bus_metro_insurance/bus_metro_insurance_SE.png"] = ("/assets/businesses/bus_metro_insurance/bus_metro_insurance _SE.png",152,176),
        ["/assets/businesses/bus_metro_insurance/bus_metro_insurance_SW.png"] = ("/assets/businesses/bus_metro_insurance/bus_metro_insurance _SW.png",151,176),
        ["/assets/decorations/deco_valentine_tree_B/deco_valentine_tree_B_SE.png"] = ("/assets/decorations/deco_valentine_tree_B/deco_valentine_tree_B__SE.png",117,96),
        ["/assets/decorations/deco_valentine_tree_B/deco_valentine_tree_B_SW.png"] = ("/assets/decorations/deco_valentine_tree_B/deco_valentine_tree_B__SW.png",114,97),
        ["/assets/downtown/pbusinesses/dtwn_bus_real-estate-office/dtwn_bus_real-estate-office_SE.png"] = ("/assets/downtown/pbusinesses/dtwn_bus_real-estate-office/dtwn_bus_real_estate_office_SE.png",212,226),
        ["/assets/downtown/pbusinesses/dtwn_bus_real-estate-office/dtwn_bus_real-estate-office_SW.png"] = ("/assets/downtown/pbusinesses/dtwn_bus_real-estate-office/dtwn_bus_real_estate_office_SW.png",208,226),
        ["/assets/municipals/mun_material_icons/viral_bowtie_64x64.png"] = ("/assets/municipals/mun_material_icons/viral_bow_tie_64x64.png",64,64),
        ["/assets/municipals/mun_metro_symphonyhall/mun_metro_symphonyhall_SE.png"] = ("/assets/municipals/mun_metro_symphonyhall/mun_metro_symphonyhall _SE.png",245,211),
        ["/assets/municipals/mun_metro_symphonyhall/mun_metro_symphonyhall_SW.png"] = ("/assets/municipals/mun_metro_symphonyhall/mun_metro_symphonyhall _SW.png",258,210),
        ["/assets/municipals/mun_spaceSaver_neighborhood/mun_spaceSaver_neighborhood_s4_SE.png"] = ("/assets/municipals/mun_spaceSaver_neighborhood/mun_spaceSaver_neighborhood_s4__SE.png",416,424),
        ["/assets/NPC/NPC_lake/roller_skates/Roller_blader_man/texture/NPC_m_tex_roller_blader_1.png"] = ("/assets/downtown/NPC/NPC_peeps/Roller_blader_man/texture/NPC_m_tex_roller_blader_1.png",128,128),
        ["/assets/NPC/NPC_lake/roller_skates/Roller_blader_man/texture/NPC_m_tex_roller_blader_2.png"] = ("/assets/downtown/NPC/NPC_peeps/Roller_blader_man/texture/NPC_m_tex_roller_blader_2.png",128,128),
        ["/assets/NPC/deco_biplane/deco_biplane_anim_SW_8_278x166.png"] = ("/assets/decorations/deco_biplane/deco_biplane_anim_SW_8_278x166.png",834,498),
        ["/assets/NPC/deco_biplane/deco_biplane_shadow.png"] = ("/assets/decorations/deco_biplane/deco_biplane_shadow.png",640,480),
        ["/assets/airportUpgrades/content/bus_spa/bus_spa_SW.png"] = ("/assets/businesses/bus_spa/bus_spa_SW.png",216,128),
        ["/assets/decorations/deco_russia_flag/deco_russia_flag_ALL.png"] = ("/assets/decorations/deco_russia_flag/deco_russia_flag/deco_russia_flag_ALL.png",59,104),
        ["/assets/residences/res_russia_estate/res_russia_estate_NE.png"] = ("/assets/airportUpgrades/content/res_russia_estate/res_russia_estate_NE.png",213,150),
        ["/assets/residences/res_russia_estate/res_russia_estate_NW.png"] = ("/assets/airportUpgrades/content/res_russia_estate/res_russia_estate_NW.png",212,150),
        ["/assets/residences/res_russia_estate/res_russia_estate_SE.png"] = ("/assets/airportUpgrades/content/res_russia_estate/res_russia_estate_SE.png",210,151),
        ["/assets/residences/res_tikimansion/res_tikimansion_NE.png"] = ("/assets/airportUpgrades/content/res_tikimansion/res_tikimansion_NE.png",203,135),
        ["/assets/residences/res_tikimansion/res_tikimansion_NW.png"] = ("/assets/airportUpgrades/content/res_tikimansion/res_tikimansion_NW.png",198,148),
        ["/assets/residences/res_tikimansion/res_tikimansion_SE.png"] = ("/assets/airportUpgrades/content/res_tikimansion/res_tikimansion_SE.png",185,130),
        ["/assets/residences/res_winter11_smallholidayhouse/res_winter11_smallholidayhouse_SE.png"] = ("/assets/WorldTallest/res_winter11_smallholidayhouse/res_winter11_smallholidayhouse_SE.png",130,127),
        ["/assets/residences/res_winter11_smallholidayhouse/res_winter11_smallholidayhouse_SW.png"] = ("/assets/WorldTallest/res_winter11_smallholidayhouse/res_winter11_smallholidayhouse_SW.png",160,128),
    };
    internal static string? Find(string root,string request)
    {
        if (!Rules.TryGetValue(request,out var rule)) return null;
        var donor=FallbackAssetMiddleware.FindCaseInsensitiveAsset(root,rule.Path);
        if(donor is null) return null;
        try
        {
            using var stream=File.OpenRead(donor);
            Span<byte> header=stackalloc byte[33];
            stream.ReadExactly(header);
            if(!header[..8].SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}) ||
                BinaryPrimitives.ReadUInt32BigEndian(header[8..12])!=13 ||
                !header[12..16].SequenceEqual("IHDR"u8) ||
                BinaryPrimitives.ReadInt32BigEndian(header[16..20])!=rule.Width ||
                BinaryPrimitives.ReadInt32BigEndian(header[20..24])!=rule.Height) return null;
            return donor;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){return null;}
    }
}
