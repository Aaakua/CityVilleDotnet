using System.Security.Cryptography;
using SkiaSharp;

namespace CityVilleDotnet.Api.Middleware;

internal static class ReviewedAtlases
{
    private sealed record Sheet(string Source, string Digest, int Width = 0, int Height = 0, int FrameWidth = 0, int Top = 0);

    private static readonly Dictionary<string, Sheet> Sheets = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/assets/residences/res_waterfall_expansion_house01/fountain_38x42.png"] =
            new("/assets/decorations/deco_fountain_anim/fountain_38x42.png", "da07c4498aaefd41b725bf0bd5b70e14f3cb24be7651c2b1c754f9dedb3b4db9"),
        ["/assets/residences/res_waterfall_expansion_house03/fountain_38x42.png"] =
            new("/assets/decorations/deco_fountain_anim/fountain_38x42.png", "da07c4498aaefd41b725bf0bd5b70e14f3cb24be7651c2b1c754f9dedb3b4db9"),
        ["/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SE/3D_Holiday_Saga_Aurora_Castle_48_156x128_1_SE.png"] =
            new("/assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_156x128_1_SE.png", "42bbb4c8d8243b8d5a4dcc24880272be203e94fc580cd0b4b9e1b844b9481c28"),
        ["/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SE/3D_Holiday_Saga_Aurora_Castle_48_156x128_2_SE.png"] =
            new("/assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_156x128_2_SE.png", "c8443eb9bf39ac16ebae706ccf3e0317fa7601ff4046038b35bd02e8fd3a392d"),
        ["/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SE/3D_Holiday_Saga_Aurora_Castle_48_188x140_1_SE.png"] =
            new("/assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_188x140_1_SE.png", "41cd4169abaf8d2e0f17d795a9f117021b8bfcbc1f7cc5508a9c63a8346e7d56"),
        ["/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SE/3D_Holiday_Saga_Aurora_Castle_48_188x140_2_SE.png"] =
            new("/assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_188x140_2_SE.png", "a187de774101720459abb31f16186593cd65c6357ac90f9b44201bc3091f75df"),
        ["/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SE/3D_Holiday_Saga_Aurora_Castle_48_220x136_1_SE.png"] =
            new("/assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_220x136_1_SE.png", "1c48c9e0755a01b7896519849dd815a748dd604054d3b265a9a9da15b0be2a45"),
        ["/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SE/3D_Holiday_Saga_Aurora_Castle_48_220x136_2_SE.png"] =
            new("/assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_220x136_2_SE.png", "38d98eafbebf17fc66409baef8ff082d35d879c72b0782c7ea287e3c451047d0"),
        ["/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SW/3D_Holiday_Saga_Aurora_Castle_48_156x128_1_SW.png"] =
            new("/assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_156x128_1_SW.png", "0277706bc5d54434fe8f42135bd03fb0e465e5dd1f09de6e1acbb9cb79da5566"),
        ["/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SW/3D_Holiday_Saga_Aurora_Castle_48_188x140_1_SW.png"] =
            new("/assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_188x140_1_SW.png", "27f264e7f24cb241ce95ba6ae7cf4ead2a58f64ad7487581dd6c27db69b97e9b"),
        ["/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SW/3D_Holiday_Saga_Aurora_Castle_48_188x140_2_SW.png"] =
            new("/assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_188x140_2_SW.png", "bf67963c165ab36260dd9067ea5327e73c4800c188149bb63e137e5fa39227b0"),
        ["/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SW/3D_Holiday_Saga_Aurora_Castle_48_220x136_1_SW.png"] =
            new("/assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_220x136_1_SW.png", "3abfbbaac48c0b02a64fba3b419bc227dd68efe562fbce0acd86a4dc90103cc5"),
        ["/assets/BS0202_PrecinctOffice_Anim_SE_Anim.png"] =
            new("/assets/bldg_mun/Level_2_PrecinctOffice/BS0202_PrecinctOffice_Anim_SE_Anim.png", "7ec472b79c56f2d38723843a8368e4d68d0e7649c329570cbcf88b010ccee6a9"),
        ["/assets/BS0202_PrecinctOffice_Anim_SW_Anim.png"] =
            new("/assets/bldg_mun/Level_2_PrecinctOffice/BS0202_PrecinctOffice_Anim_SW_Anim.png", "2f472fa117f0e901ddb8cb0fd4103f1796f7e3f356f0df0194716bd9fffa95de"),
        ["/assets/char_deliveryVan_Move_NE_Anim.png"] =
            new("/assets/NPC/Car_deliveryvan/char_deliveryVan_Move_NE_Anim.png", "7922757733ec2efa94781cc232a8d17ca8e2f0f6dcfdfd9eee15b8b01f2317a1"),
        ["/assets/char_deliveryVan_Move_NW_Anim.png"] =
            new("/assets/NPC/Car_deliveryvan/char_deliveryVan_Move_NW_Anim.png", "dab3fab7b1ae556bc7f582daca1c6a6ba3b279d9f168ae31bc25613e1972d179"),
        ["/assets/char_deliveryVan_Move_SE_Anim.png"] =
            new("/assets/NPC/Car_deliveryvan/char_deliveryVan_Move_SE_Anim.png", "3a74132eec7ece1ea8576f485d2482cce4d6dcaf66ae1cefa80f6ef0e9059294"),
        ["/assets/char_deliveryVan_Move_SW_Anim.png"] =
            new("/assets/NPC/Car_deliveryvan/char_deliveryVan_Move_SW_Anim.png", "84102e820fcebc7057dc0b183741c652c0d076932f5a71cf49bed814d81c21e6"),
        ["/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SW/3D_Holiday_Saga_Aurora_Castle_48_156x128_2_SW.png"] =
            new("/assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_156x128_2_SW.png", "939c39d9b75efc6af5fa416ddcc8237d5362202be525c3aca4fdfafbab448e20", 78, 128, 78, 0),
        ["/assets/Holiday2013Sage/saga3/3D_Holiday_Saga_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_animate/SW/3D_Holiday_Saga_Aurora_Castle_48_220x136_2_SW.png"] =
            new("/assets/residences/res_Aurora_Castle/3D_Holiday_Saga_Aurora_Castle_48_220x136_2_SW.png", "cace4320cf98e8ed2413d755f736c953527fdd7e5ebeb1491f39c501a620b393", 106, 134, 104, 8),
    };

    internal static byte[]? Find(string root, string path)
    {
        // Exported XML fragments sometimes have two slashes after assets.
        if (path.StartsWith("/assets//", StringComparison.OrdinalIgnoreCase))
            path = "/assets/" + path[9..];
        if (!Sheets.TryGetValue(path, out var spec)) return null;
        var file = FallbackAssetMiddleware.FindCaseInsensitiveAsset(root, spec.Source);
        if (file == null || new FileInfo(file).Length > 2000000) return null;
        var data = File.ReadAllBytes(file);
        if (Convert.ToHexStringLower(SHA256.HashData(data)) != spec.Digest) return null;
        if (spec.Width == 0) return data;

        // Two right-hand SW layers have extra transparent pixels per cell.
        // Keep the first layer top-aligned and the second bottom-aligned.
        using var codec = SKCodec.Create(new MemoryStream(data));
        if (codec == null || codec.Info.Width != spec.Width * 7 || codec.Info.Height != spec.Height * 7)
            return null;
        using var source = new SKBitmap(new SKImageInfo(codec.Info.Width, codec.Info.Height,
            SKColorType.Rgba8888, SKAlphaType.Unpremul));
        if (codec.GetPixels(source.Info, source.GetPixels()) != SKCodecResult.Success) return null;
        using var target = new SKBitmap(new SKImageInfo(spec.FrameWidth * 7, 126 * 7,
            SKColorType.Rgba8888, SKAlphaType.Unpremul));
        var input = source.Bytes;
        var output = new byte[target.ByteCount];
        for (var y = 0; y < target.Height; y++)
        {
            var sy = y / 126 * spec.Height + spec.Top + y % 126;
            for (var col = 0; col < 7; col++)
                input.AsSpan(sy * source.RowBytes + col * spec.Width * 4, spec.FrameWidth * 4)
                    .CopyTo(output.AsSpan(y * target.RowBytes + col * spec.FrameWidth * 4, spec.FrameWidth * 4));
        }
        System.Runtime.InteropServices.Marshal.Copy(output, 0, target.GetPixels(), output.Length);
        using var image = SKImage.FromBitmap(target);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }
}