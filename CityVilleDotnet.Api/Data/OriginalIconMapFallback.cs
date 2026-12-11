using SkiaSharp;

namespace CityVilleDotnet.Api.Data;

// Explicit, same-object, low-resolution reconstructions. No generic map-art fallback.
internal static class OriginalIconMapFallback
{
    internal record Spec(string Icon, int Width, int Height);

    internal static Spec? Find(string path)
    {
        const string water = "/assets/skyscrapers/sky_water_skyscraper/sky_water_skyscraper_lv";
        const string hood = "/assets/neighborhoods/neig_neighborhood16/neig_neighborhood16_";
        if (path == hood + "lv1_SW.png" || path == hood + "lv1_SE.png")
            return new Spec(hood + "icon.png", 320, 394);
        (int w, int h)[] sizes = [(137,240),(152,302),(161,344),(167,344),(178,392),(178,430)];
        for (var i = 0; i < sizes.Length; i++)
            if (path == water + (i+1) + "_SW.png")
                return new Spec(water + (i+1) + "_icon.png", sizes[i].w, sizes[i].h);
        return null;
    }

    internal static byte[]? Render(byte[] png, Spec spec)
    {
        if (png.Length < 33 || !png.AsSpan(0,8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10}) ||
            !png.AsSpan(12,4).SequenceEqual("IHDR"u8) ||
            System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16,4)) != 75 ||
            System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20,4)) != 75) return null;
        using var image = SKBitmap.Decode(png);
        if (image is null || image.Width != 75 || image.Height != 75) return null;
        int left = 75, top = 75, right = -1, bottom = -1;
        for (int y = 0; y < 75; y++)
            for (int x = 0; x < 75; x++)
                if (image.GetPixel(x,y).Alpha != 0)
                {
                    left = Math.Min(left,x); top = Math.Min(top,y);
                    right = Math.Max(right,x); bottom = Math.Max(bottom,y);
                }
        if (right < left || bottom < top) return null;
        var w = right-left+1;
        var h = bottom-top+1;
        var scale = Math.Min((float)spec.Width/w, (float)spec.Height/h);
        // Keep proportions and align the visible base to the bottom of the original render box.
        var x0 = (spec.Width-w*scale)/2-left*scale;
        var y0 = spec.Height-h*scale-top*scale;
        using var output = new SKBitmap(spec.Width,spec.Height);
        using var canvas = new SKCanvas(output);
        canvas.Clear(SKColors.Transparent);
        canvas.DrawBitmap(image, SKRect.Create(x0,y0,75*scale,75*scale), SKSamplingOptions.Default);
        using var encoded = SKImage.FromBitmap(output);
        using var data = encoded.Encode(SKEncodedImageFormat.Png,100);
        return data.ToArray();
    }
}
