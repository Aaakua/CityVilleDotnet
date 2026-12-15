using SkiaSharp;

namespace CityVilleDotnet.Api.Middleware;

// Exhaustive list of single-frame replacements. Stage and footprint are part of the key.
internal sealed record SiteSprite(string Source, int Width, int Height, bool Train = false)
{
    private const string Site = "/assets/construction/buildup2x4_";
    private const string Rail = "/assets/NPC/Car_train/Train_cart_";

    public static SiteSprite? Find(string path) => path switch
    {
        Site + "1_SE.png" or Site + "1_NW.png" => new("/assets/construction/buildup3x6_1_SE.png", 180, 90),
        Site + "1_SW.png" or Site + "1_NE.png" => new("/assets/construction/buildup3x6_1_SW.png", 180, 108),
        Site + "2_SE.png" or Site + "2_NW.png" => new("/assets/construction/buildup3x6_2_SE.png", 180, 90),
        Site + "2_SW.png" or Site + "2_NE.png" => new("/assets/construction/buildup3x6_2_SW.png", 180, 109),
        Rail + "SE_172x92.png" => new(Rail + "SW_178x106.png", 178, 106, true),
        _ => null
    };

    public byte[]? Render(string root)
    {
        using var source = CatalogPortrait.Decode(root, Source);
        if (source == null || source.Width != Width || source.Height != Height) return null;
        int w = Train ? 172 : 120;
        int h = Train ? 92 : (int)Math.Round(Height * 2d / 3);
        using var target = new SKBitmap(w, h);
        using var canvas = new SKCanvas(target);
        canvas.Clear(SKColors.Transparent);
        if (Train)
        {
            canvas.Translate(w, 0);
            canvas.Scale(-1, 1);
        }
        var content = Train ? (int)Math.Round(Width * (double)h / Height) : w;
        canvas.DrawBitmap(source, SKRect.Create((w - content) / 2, 0, content, h),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var image = SKImage.FromBitmap(target);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
