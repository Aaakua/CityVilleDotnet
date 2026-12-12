using System.Buffers.Binary;
using SkiaSharp;

namespace CityVilleDotnet.Api.Data;

// Local-only compatibility art made from the surviving baby animation.
// No proprietary image is embedded in the repository.
internal static class WhaleAtlasFallback
{
    internal const string BabyFolder = "/assets/decorations/deco_whale_rescue_baby/";
    internal const string MamaFolder = "/assets/decorations/deco_whale_rescue_mama/";
    internal const string BabySw = BabyFolder + "deco_wahle_rescue_baby_happy_SW_30_68x48.png";
    internal const string BabySe = BabyFolder + "deco_wahle_rescue_baby_happy_SE_30_68x48.png";

    internal sealed record Spec(int Width, int Height, int Frames, bool East);
    private static readonly Dictionary<string, Spec> Targets = new(StringComparer.OrdinalIgnoreCase)
    {
        [MamaFolder + "deco_whale_rescue_mama_trapped_anim_SW_24_130x104.png"] = new(130,104,24,false),
        [MamaFolder + "deco_whale_rescue_mama_trapped_anim_SE_24_130x104.png"] = new(130,104,24,true),
        [MamaFolder + "deco_whale_rescue_mama_sad_anim_SW_24_130x94.png"] = new(130,94,24,false),
        [MamaFolder + "deco_whale_rescue_mama_sad_anim_SE__24_130x94.png"] = new(130,94,24,true),
        [MamaFolder + "deco_whale_rescue_mama_sad_anim_SE_24_130x94.png"] = new(130,94,24,true),
        [MamaFolder + "deco_whale_rescue_mama_happy_anim_SW_48_102x86.png"] = new(102,86,48,false),
        [MamaFolder + "deco_whale_rescue_mama_happy_anim_SE_48_102x86.png"] = new(102,86,48,true),
        [BabySw] = new(68,48,30,false),
        [BabySe] = new(68,48,30,true),
    };

    internal static Spec? Find(string path) => Targets.GetValueOrDefault(path);

    private static SKBitmap? DecodeGrid(byte[] bytes, int width, int height, int frames)
    {
        if (bytes.Length is < 33 or > 4_194_304 ||
            !bytes.AsSpan(0,8).SequenceEqual(new byte[] { 137,80,78,71,13,10,26,10 }) ||
            BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(8,4)) != 13 ||
            !bytes.AsSpan(12,4).SequenceEqual("IHDR"u8)) return null;
        var w = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16,4));
        var h = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20,4));
        if (w <= 0 || h <= 0 || w > 8192 || h > 8192 || (long)w*h > 8_000_000 ||
            w % width != 0 || h % height != 0 || (long)(w/width)*(h/height) < frames) return null;
        var bitmap = SKBitmap.Decode(bytes);
        if (bitmap is null || bitmap.Width != w || bitmap.Height != h)
        {
            bitmap?.Dispose();
            return null;
        }
        return bitmap;
    }

    internal static bool IsCompatible(byte[] bytes, Spec target)
    {
        using var image = DecodeGrid(bytes,target.Width,target.Height,target.Frames);
        return image is not null;
    }

    internal static byte[]? AdaptBaby(byte[] bytes, Spec target, bool donorEast)
    {
        using var source = DecodeGrid(bytes,68,48,30);
        if (source is null) return null;
        // Row-major grid is a compatibility assumption. Each cell is individually
        // transformed, never the entire sheet, to preserve the expected frame order.
        var columns = target.Frames == 48 ? 8 : 6;
        var rows = (target.Frames + columns - 1)/columns;
        using var output = new SKBitmap(columns*target.Width,rows*target.Height);
        using var canvas = new SKCanvas(output);
        canvas.Clear(SKColors.Transparent);
        var sourceColumns = source.Width/68;
        var scale = Math.Min(target.Width/68f,target.Height/48f);
        var drawWidth=68*scale; var drawHeight=48*scale;
        for(var i=0;i<target.Frames;i++)
        {
            var j=i*30/target.Frames;
            var src=SKRect.Create((j%sourceColumns)*68,(j/sourceColumns)*48,68,48);
            var x=(i%columns)*target.Width;
            var y=(i/columns)*target.Height;
            canvas.Save();
            canvas.Translate(x+target.Width/2f,y+target.Height);
            if(target.East!=donorEast) canvas.Scale(-1,1);
            canvas.DrawBitmap(source,src,SKRect.Create(-drawWidth/2,-drawHeight,drawWidth,drawHeight),SKSamplingOptions.Default);
            canvas.Restore();
        }
        using var image=SKImage.FromBitmap(output);
        using var data=image.Encode(SKEncodedImageFormat.Png,100);
        return data.ToArray();
    }
}
