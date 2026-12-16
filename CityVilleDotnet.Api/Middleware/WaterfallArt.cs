using System.Runtime.InteropServices;
using SkiaSharp;

namespace CityVilleDotnet.Api.Middleware;

// Reconstruct only the documented waterfall layers. Geometry is per orientation.
internal sealed record WaterfallArt(int Level, bool East, int Width, int Height, int Frames = 1)
{
    private const string Folder = "/assets/powerstations/pow_waterfall/";
    internal const string FirstEast = "assets/powerstations/pow_waterfall/SE_pow_waterfall_level_1_anim_10_60x66.png";
    internal const string FirstWest = "assets/powerstations/pow_waterfall/SW_pow_waterfall_level_1_anim_10_60x66.png";

    public static WaterfallArt? Find(string path)
    {
        if (!path.StartsWith(Folder, StringComparison.Ordinal)) return null;
        string name = path[Folder.Length..];
        if (name.StartsWith("SE_", StringComparison.Ordinal) || name.StartsWith("SW_", StringComparison.Ordinal))
        {
            bool east = name[1] == 'E';
            return name[3..] switch
            {
                "pow_waterfall_level_1_anim_10_60x66.png" when east => new(1, true, 60, 66, 10),
                "pow_waterfall_level_2_anim_10_62x74.png" => new(2, east, 62, 74, 10),
                "pow_waterfall_level_3_animB_10_44x68.png" => new(3, east, 44, 68, 10),
                "pow_waterfall_level_4_animC_5_60x104.png" => new(4, east, 60, 104, 5),
                "pow_waterfall_level_4_animD_5_32x40.png" => new(5, east, 32, 40, 5),
                "pow_waterfall_level_5_anim_5_28x72.png" => new(6, east, 28, 72, 5),
                _ => null
            };
        }
        return name switch
        {
            "pow_waterfall_level_1_SE.png" => new(1, true, 294, 226),
            "pow_waterfall_level_2_SW.png" => new(2, false, 282, 218),
            "pow_waterfall_level_2_SE.png" => new(2, true, 284, 218),
            "pow_waterfall_level_3_SW.png" => new(3, false, 282, 250),
            "pow_waterfall_level_3_SE.png" => new(3, true, 282, 250),
            "pow_waterfall_level_4_SW.png" => new(4, false, 310, 254),
            "pow_waterfall_level_4_SE.png" => new(4, true, 275, 253),
            _ => null
        };
    }

    private static int[]? Read(string root, string path, int w, int h)
    {
        using var bmp = CatalogPortrait.Decode(root, path);
        if (bmp is null || bmp.Width != w || bmp.Height != h) return null;
        return MemoryMarshal.Cast<SKColor, int>(bmp.Pixels.AsSpan()).ToArray();
    }

    public byte[]? Render(string root)
    {
        int[] pixels;
        int stride = Frames == 1 ? Width : Width * (Frames == 10 ? 4 : 3);
        if (Frames == 10 && Level == 1)
        {
            var first = Read(root, "/" + FirstWest, 240, 198);
            if (first == null) return null;
            for (int frame = 0; frame < Frames; frame++)
            for (int y = 0; y < Height; y++)
                Array.Reverse(first, (frame / 4 * Height + y) * stride + frame % 4 * Width, Width);
            pixels = first;
        }
        else
        {
            var high = Level == 1 ? Array.Empty<int>() : East
                ? Read(root, Folder + "pow_waterfall_level_5_SE.png", 284, 314)
                : Read(root, Folder + "pow_waterfall_level_5_SW.png", 318, 316);
            if (high == null) return null;
            var low = Level == 6 ? Array.Empty<int>() : Read(root, Folder + "pow_waterfall_level_1_SW.png", 292, 226);
            if (low == null) return null;
            pixels = Frames == 1
                ? Terrain(Level, East, Width, Height, low, high)
                : Flow(Level, East, Width, Height, Frames, low, high);
        }
        if (!pixels.Any(c => (uint)c >> 24 > 0)) return null;
        using var bitmap = new SKBitmap(stride, pixels.Length / stride);
        bitmap.Pixels = MemoryMarshal.Cast<int, SKColor>(pixels.AsSpan()).ToArray();
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    // The surviving first and last stages share a river bed. Register their layers
    // in the coordinates of the XML bitmap, not the screen or the item footprint.
    internal static int[] Terrain(int level, bool east, int w, int h, int[] low, int[] high, int x0 = 0, int y0 = 0)
    {
        int[] output = new int[w * h];
        int fullWidth = east ? 284 : 318;
        int Low(int x, int y) => x is >= 0 and < 292 && y is >= 0 and < 226 ? low[y * 292 + x] : 0;
        int High(int x, int y) => x >= 0 && x < fullWidth && y >= 0 && y < (east ? 314 : 316)
            ? high[y * fullWidth + x] : 0;
        for (int y = y0; y < y0 + h; y++)
        for (int x = x0; x < x0 + w; x++)
        {
            int bed = level switch { 3 => 30, 4 => 36, _ => 0 };
            int dy = level == 1 ? y : (int)Math.Round((y - bed) * 225d / 217);
            int mid = level switch { 1 => 128, 2 => east ? 124 : 129, _ => east ? 124 : 132 };
            int dx = (int)Math.Round((x - mid) * (level == 1 ? 1 : 1.035));
            int basePixel = Low(134 + (east ? -dx : dx), dy);
            if (east)
            {
                // Cast shadows keep their lighting direction even on the reverse view.
                if ((basePixel & 0xFFFFFF) == 0) basePixel = 0;
                int shadow = Low(134 + dx, dy);
                if (basePixel == 0 && dy > 104 && (shadow & 0xFFFFFF) == 0) basePixel = shadow;
            }
            int pixel = basePixel;
            int sx = x + (east ? 1 : 0);
            int sy = y + (level == 2 ? 97 : level == 3 ? 66 : 62);
            int upper = level == 1 ? 0 : High(sx, sy);
            if (level >= 2)
            {
                // Rocks progressively appear at the foot of the lower falls.
                int riverX = east ? 120 : 128;
                int distance = Math.Abs(x - riverX);
                if (sy is > 219 and < 272 && distance < 22 && (uint)upper >> 24 > 230)
                    pixel = upper;
            }
            if (level >= 3)
            {
                // The side chute opens at stage four. Until then retain the lower bank.
                int bank = east ? 248 - x : x;
                if (level == 4 || bank < 127 + Math.Clamp(y - 90, 0, 50) / 2)
                    pixel = upper;
                // The final summit does not belong to these two earlier stages.
                if (y < 85)
                {
                    int crown = High(sx + (east ? -15 : 15), y);
                    int green = (crown >> 8) & 255;
                    bool leaf = green > ((crown >> 16) & 255) && green > (crown & 255);
                    if (y < 46 + Math.Abs(bank - 106) / 8 && (level == 3 || bank < 180)) pixel = 0;
                    // Low fir groups under the summit hide the exposed bank at the join.
                    if (bank is >= 42 and <= 184)
                    {
                        int trunk = bank < 75 ? 67 : bank < 100 ? 88 : bank < 147 ? 137 : 157;
                        int ty = y - (trunk == 67 ? 20 : trunk == 157 ? 21 : 13);
                        if (ty is >= 0 and < 49 && Math.Abs(bank - trunk) <= ty / 3 + 1)
                        {
                            int pine = Low(145 + bank - trunk, ty);
                            if ((uint)pine >> 24 > 30) pixel = pine;
                        }
                    }
                    if ((uint)crown >> 24 > 60 && (y < 49 || (y < 55 && bank is > 83 and < 122) || leaf))
                        pixel = crown;
                    // Connect the source pool to the lower lip, where the fifth tier used to be.
                    if (y is >= 48 and < 67)
                    {
                        int center = 112 - (y - 48) * 2 / 3;
                        int lateral = bank - center;
                        if (Math.Abs(lateral) <= 8 + (y - 48) / 5)
                            pixel = High(east ? 151 - lateral : 99 + lateral, 121 + (y - 48) / 2);
                    }
                }
            }
            output[(y - y0) * w + x - x0] = pixel;
        }
        return output;
    }

    private static bool IsWater(int color)
    {
        int red = (color >> 16) & 255, green = (color >> 8) & 255, blue = color & 255;
        return (uint)color >> 24 >= 200 && blue >= 65 && blue - red >= 35 && green - red >= 30;
    }

    // An atlas can be shared by up to four stages. Compare the same cell at
    // each XML offset relative to its terrain before drawing any moving foam.
    private static bool[] SharedChannel(int layer, bool east, int w, int h, int[] low, int[] high)
    {
        var allowed = new bool[w * h];
        Array.Fill(allowed, true);

        void Intersect(int stage, int x, int y)
        {
            var crop = Terrain(stage, east, w, h, low, high, x, y);
            for (int i = 0; i < crop.Length; i++)
                allowed[i] &= IsWater(crop[i]);
        }

        switch (layer)
        {
            case 2:
                Intersect(2, east ? 94 : 98, east ? 104 : 106);
                Intersect(3, east ? 93 : 99, east ? 136 : 135);
                Intersect(4, east ? 95 : 96, east ? 137 : 141);
                break;
            case 3:
                Intersect(3, east ? 127 : 84, east ? 59 : 58);
                Intersect(4, east ? 129 : 82, east ? 60 : 62);
                break;
            case 4:
                Intersect(4, east ? 46 : 148, east ? 109 : 110);
                break;
            case 5:
                Intersect(4, east ? 98 : 123, 98);
                break;
        }
        return allowed;
    }

    // Positions are local to the intact fifth-stage raster. The XML reuses the lower
    // streams at different offsets as the station grows. Only paint the water channel.
    internal static int[] Flow(int layer, bool east, int w, int h, int count, int[] low, int[] high)
    {
        var (left, top) = (layer, east) switch
        {
            (2, false) => (99, 204), (2, true) => (95, 199),
            (3, false) => (82, 121), (3, true) => (128, 122),
            (4, false) => (146, 169), (4, true) => (45, 169),
            (5, false) => (120, 158), (5, true) => (98, 159),
            _ => east ? (104, 55) : (120, 55)
        };
        int columns = count == 10 ? 4 : 3;
        int[] result = new int[columns * w * ((count + columns - 1) / columns) * h];
        int pitch = east ? 284 : 318;
        var mask = SharedChannel(layer, east, w, h, low, high);
        for (int frame = 0; frame < count; frame++)
        {
            double t = frame / (double)count;
            int start = (frame / columns * h * columns + frame % columns) * w;
            for (int y = 1; y < h - 1; y++)
            for (int x = 1; x < w - 1; x++)
            {
                int c = high[(y + top) * pitch + x + left];
                if (!mask[y * w + x] || !IsWater(c)) continue;
                double a = (east ? w - 1 - x : x) / (double)w;
                double v = y / (double)h;
                if (layer == 4 && a < 0.14 && v < .70) continue;
                double crest = v * (layer == 2 ? 3 : 2) - t + a * .25 + .025 * Math.Sin(21 * a + t * Math.Tau);
                double band = Math.Abs(crest - Math.Round(crest));
                double ripple = Math.Max(0, 1 - band * 19);
                double shimmer = .6 + .4 * Math.Sin(37 * a + 4 * v + t * Math.Tau);
                double bubble = .5 + .5 * Math.Sin(2.4 * x + 1.9 * y + 2 * Math.Sin(x * y + 1.2) + t * Math.Tau);
                double pool = Math.Abs(v - .86 + .04 * Math.Cos(15 * a + t * Math.Tau));
                double spray = Math.Max(0, 1 - pool * 9) * (.14 + .86 * bubble);
                double fall = Math.Pow(Math.Max(0, Math.Sin(55 * a + 3 * v + .7 * Math.Cos(t * Math.Tau + 7 * a))), 6);
                double feather = Math.Min(1, Math.Min(Math.Min(x, w - x), Math.Min(y, h - y)) / 5d);
                int alpha = Math.Min(230, (int)(feather * (ripple * (55 + 140 * shimmer) + spray * 209 + fall * 34 * (1 - v))));
                if (alpha > 4) result[start + y * columns * w + x] = (alpha << 24) | 0xE6FCFF;
            }
        }
        return result;
    }
}
