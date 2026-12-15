using SkiaSharp;

namespace CityVilleDotnet.Api.Middleware;

internal enum Surface { Earth, Rutted, Overlay, Pavement }

internal sealed record RoadSprite(string Source, Surface Material, int Width = 120, int Height = 61, int X = 0, int Y = 0)
{
    // The XML role determines the reference, including the four reversed cap orientations.
    public static RoadSprite? Find(string path) => path switch
    {
        "/assets/road/cracked/4way_lines_u.png" => new("city03_NE.png", Surface.Pavement),
        "/assets/road/cracked/corner_manhole_n.png" => new("city02_NE.png", Surface.Pavement),
        "/assets/road/cracked/corner_manhole_s.png" => new("city02_SW.png", Surface.Pavement),
        "/assets/road/cracked/corner_manhole_e.png" => new("city02_SE.png", Surface.Pavement),
        "/assets/road/cracked/corner_manhole_w.png" => new("city02_NW.png", Surface.Pavement),
        "/assets/road/cracked/endcap_round_nw.png" => new("city09_SE.png", Surface.Pavement),
        "/assets/road/cracked/endcap_round_se.png" => new("city09_NW.png", Surface.Pavement),
        "/assets/road/cracked/endcap_round_sw.png" => new("city09_NE.png", Surface.Pavement),
        "/assets/road/cracked/endcap_round_ne.png" => new("city09_SW.png", Surface.Pavement),
        "/assets/road/cracked/urban_tshape_nw.png" => new("city05_SE.png", Surface.Pavement),
        "/assets/road/cracked/urban_tshape_ne.png" => new("city05_SW.png", Surface.Pavement),
        "/assets/road/cracked/straightaway_lines_e.png" => new("city04_SE.png", Surface.Pavement),
        "/assets/road/cracked/straightaway_lines_n.png" => new("city04_SW.png", Surface.Pavement),
        "/assets/road/cracked/urban_tshape_se.png" => new("city05_NW.png", Surface.Pavement),
        "/assets/road/cracked/urban_tshape_sw.png" => new("city05_NE.png", Surface.Pavement),
        "/assets/road/dirt/dirtroad01_NW.png" => new("city09_NW.png", Surface.Earth),
        "/assets/road/dirt/dirtroad01_NE.png" => new("city09_NE.png", Surface.Earth),
        "/assets/road/dirt/dirtroad01_SE.png" => new("city09_SE.png", Surface.Earth),
        "/assets/road/dirt/dirtroad01_SW.png" => new("city09_SW.png", Surface.Earth),
        "/assets/road/dirt/dirtroad02_NE.png" => new("city02_NE.png", Surface.Earth),
        "/assets/road/dirt/dirtroad02_NW.png" => new("city02_NW.png", Surface.Earth),
        "/assets/road/dirt/dirtroad02_SE.png" => new("city02_SE.png", Surface.Earth),
        "/assets/road/dirt/dirtroad02_SW.png" => new("city02_SW.png", Surface.Earth),
        "/assets/road/dirt/dirtroad03_NE.png" => new("city03_NE.png", Surface.Earth),
        "/assets/road/dirt/dirtroad04-2_SE.png" => new("city04_SE.png", Surface.Rutted),
        "/assets/road/dirt/dirtroad04-2_SW.png" => new("city04_SW.png", Surface.Rutted),
        "/assets/road/dirt/dirtroad04_SW.png" => new("city04_SW.png", Surface.Earth),
        "/assets/road/dirt/dirtroad04_SE.png" => new("city04_SE.png", Surface.Earth),
        "/assets/road/dirt/dirtroad05_NW.png" => new("city05_NW.png", Surface.Earth),
        "/assets/road/dirt/dirtroad05_SE.png" => new("city05_SE.png", Surface.Earth),
        "/assets/road/dirt/dirtroad05_NE.png" => new("city05_NE.png", Surface.Earth),
        "/assets/road/dirt/dirtroad05_SW.png" => new("city05_SW.png", Surface.Earth),
        "/assets/road/dirt/dirtroad07_SE.png" => new("city07_NW.png", Surface.Overlay, 75, 38, -2, 0),
        "/assets/road/dirt/dirtroad07_SW.png" => new("city07_NE.png", Surface.Overlay, 75, 38, 47, 0),
        "/assets/road/dirt/dirtroad07_NE.png" => new("city07_SW.png", Surface.Overlay, 72, 36, -2, 25),
        "/assets/road/dirt/dirtroad07_NW.png" => new("city07_SE.png", Surface.Overlay, 74, 37, 46, 24),
        _ => null
    };

    // Texture coordinates repeat across the two isometric tile axes.
    private static int Grain(int x, int y)
    {
        uint n = unchecked((uint)(x * 374761393 + y * 668265263));
        n = unchecked((n ^ (n >> 13)) * 1274126177u);
        return (int)((n ^ (n >> 16)) & 31) - 16;
    }

    private static int Clamp(int n) => Math.Clamp(n, 0, 255);

    // Direction bits name the edges the path reaches in the 120 x 61 tile.
    // NW = 1, NE = 2, SE = 4, SW = 8. Earth caps have a rounded terminal.
    private int OpenEdges => Source switch
    {
        "city09_SW.png" => 8, "city09_NE.png" => 2, "city09_SE.png" => 4, "city09_NW.png" => 1,
        "city02_NE.png" => 12, "city02_NW.png" => 6, "city02_SE.png" => 9, "city02_SW.png" => 3,
        "city04_SE.png" => 5, "city04_SW.png" => 10,
        "city05_NE.png" => 13, "city05_NW.png" => 14, "city05_SE.png" => 11, "city05_SW.png" => 7,
        _ => 15
    };

    internal int Shade(int x, int y, int r, int g, int b, int a)
    {
        if (a < 8) return 0;
        int u = x + 2 * y, v = x - 2 * y + 120;
        int fine = Grain(x, y);
        int broad = Grain(u / 7, v / 7);
        int light = (r + g + b) / 3;
        if (Material == Surface.Pavement)
        {
            int wear = fine / 5 + broad / 6;
            // Offset joints in the concrete and retain the painted traffic markings.
            bool curb = light > 145 && b < g && r - b < 56;
            if (curb)
            {
                int seam = (u + (v / 20 % 2) * 11) % 22;
                int joint = seam == 0 || v % 20 == 0 ? -21 : seam == 1 || v % 20 == 1 ? 9 : 0;
                int tone = light - 12 + wear + joint;
                r = tone + 6; g = tone; b = tone - 8;
            }
            else if (light < 135)
            {
                // Short hairline fractures, with a faint highlight at their lower edge.
                int line = u - 49 - v / 3 - Math.Abs(v % 14 - 7) / 2 - (v / 6 % 2);
                int chip = v is > 77 and < 115 && light < 93 ? (line is 0 or 1 ? -17 : line == 2 ? 7 : 0) : 0;
                if (Source.StartsWith("city02", StringComparison.Ordinal))
                {
                    int dx = x - 60, dy = 2 * (y - 30);
                    int d = dx * dx + dy * dy;
                    if (d < 64) chip = d > 43 ? -28 : d > 30 ? 16 : (dx % 3 == 0 ? -15 : 1);
                }
                int tone = light + 10 + wear + chip;
                r = tone - 3; g = tone - 2; b = tone + 4;
            }
        }
        else
        {
            bool overlay = Material == Surface.Overlay;
            int du = u - 120, dv = v - 120;
            int distance = (int)Math.Sqrt(du * du + dv * dv);
            int open = OpenEdges;
            if (((du < 0 ? 1 : 4) & open) != 0) distance = Math.Min(distance, Math.Abs(dv));
            if (((dv < 0 ? 8 : 2) & open) != 0) distance = Math.Min(distance, Math.Abs(du));
            int rough = fine / 2 + broad / 3 + Grain(u / 3, v / 3) / 4;
            int rim = overlay ? 0 : distance - 37 + fine / 9 + broad / 9;
            if (rim > 4)
            {
                if (rim > 9 || fine != 13) return 0;
                a = a * 2 / 3;
            }
            else if (rim > 0) a = a * (5 - rim) / 5;
            if (a < 26) return 0;
            int rut = 0;
            if (Material == Surface.Rutted)
            {
                int axis = Source.EndsWith("_SW.png", StringComparison.Ordinal) ? u : v;
                int d = Math.Abs(Math.Abs(axis - 120) - 18);
                rut = d < 4 ? -18 : d == 5 ? 7 : 0;
            }
            int pebble = fine == 15 && broad > 4 ? 19 : 0;
            int edge = rim >= 1 ? -37 : rim >= -2 ? -18 : rim >= -5 ? 6 : 0;
            int tone = rough + edge + rut + pebble + (overlay ? -17 : 0);
            r = 192 + tone; g = 150 + tone; b = 111 + tone;
        }
        return unchecked((a << 24) | (Clamp(r) << 16) | (Clamp(g) << 8) | Clamp(b));
    }

    public byte[]? Render(string root)
    {
        using var model = CatalogPortrait.Decode(root, "/assets/road/city/" + Source);
        if (model == null || model.Width != Width || model.Height != Height) return null;
        using var bitmap = new SKBitmap(120, 61);
        bitmap.Erase(SKColors.Transparent);
        bool visible = false;
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            int px = x + X, py = y + Y;
            if ((uint)px >= 120 || (uint)py >= 61) continue;
            var c = model.GetPixel(x, y);
            int color = Shade(px, py, c.Red, c.Green, c.Blue, c.Alpha);
            if (color == 0) continue;
            bitmap.SetPixel(px, py, new SKColor(unchecked((uint)color)));
            visible = true;
        }
        if (!visible) return null;
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
