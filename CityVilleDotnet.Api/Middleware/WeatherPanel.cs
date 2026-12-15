using System.Text;
using System.Xml.Linq;
using SkiaSharp;

namespace CityVilleDotnet.Api.Middleware;

// A native FlyFish layout. The client supplies the forecast, current inventory,
// translated text and action handlers. There is no simulated weather here.
internal static class WeatherPanel
{
    public const string Layout = "/assets/flyfish/WeatherStation.xml";
    public const string Notice = "/assets/weather/toaster-pic.png";
    public const string Sun = "/assets/weather/sunny.png";
    public const string Rain = "/assets/weather/showers.png";
    public const string Umbrella = "/assets/weather/viral_weather_umbrella_red_75x75.png";
    private static readonly Lazy<byte[]> Panel = new(Build);
    private static readonly Lazy<byte[]> Clear = new(() => Icon(false));
    private static readonly Lazy<byte[]> Wet = new(() => Icon(true));

    public static byte[]? Find(string path) => path switch
    {
        Layout => Panel.Value,
        Sun => Clear.Value,
        Rain => Wet.Value,
        _ => null
    };

    private static XElement Widget(string kind, string id, int x, int y, int w, int h, string? style = null)
    {
        var element = new XElement(kind, new XAttribute("id", id),
            new XAttribute("Location", $"{x},{y}"), new XAttribute("Size", $"{w},{h}"));
        if (kind == "JPanel")
        {
            element.SetAttributeValue("Layout", "{EmptyLayout/}");
            element.SetAttributeValue("Opaque", style == null ? "false" : "true");
            if (style != null) element.SetAttributeValue("Background", style + ",1");
        }
        else if (kind is "JButton" or "JLabel")
        {
            element.SetAttributeValue("Text", "");
            element.SetAttributeValue("HorizontalAlignment", "0");
            if (style != null) element.SetAttributeValue("class", style);
        }
        return element;
    }

    private static byte[] Build()
    {
        var root = Widget("JPanel", "rootPanel", 0, 0, 680, 486, "fff3d8");
        root.SetAttributeValue("PreferredSize", "680,486");
        root.Add(Widget("JLabel", "Title_Text", 30, 6, 620, 36),
            Widget("JPanel", "closebtnHolder", 630, 4, 44, 44),
            Widget("JButton", "close_btn", 632, 5, 40, 40, "closebutton"));
        for (int day = 1; day <= 5; day++)
        {
            int x = 16 + 130 * (day - 1);
            foreach (var type in new[] { "sunny", "showers" })
            {
                var cell = Widget("JPanel", $"{type}Holder_{day}", x, 52, 126, 164,
                    type == "sunny" ? "ffdf8b" : "bee5f5");
                cell.Add(Widget("JLabel", $"{type}DayText_{day}", 1, 3, 124, 25),
                    Widget("AssetPane", $"{type}AssetIcon_{day}", 31, 30, 64, 64),
                    Widget("JLabel", $"{type}ForecastText_{day}", 1, 99, 124, 25),
                    Widget("JLabel", $"{type}TemperatureText_{day}", 1, 127, 124, 26));
                root.Add(cell);
            }
            root.Add(Widget("JButton", $"sunnyBtn_{day}", x, 190, 120, 20));
        }
        root.Add(Widget("JLabel", "headlineDetailText", 10, 222, 660, 32));
        for (int j = 1; j <= 3; j++)
            root.Add(Widget("JLabel", $"infoText_{j}", 10 + (j - 1) * 220, 257, 220, 27));
        root.Add(Widget("JPanel", "spacerBottomRight", 16, 294, 646, 105, "f5e3bb"),
            Widget("AssetPane", "assetIcon", 26, 310, 75, 75),
            Widget("JLabel", "Buildable_1_TitleText", 106, 309, 181, 30),
            Widget("JLabel", "Buildable_1_QuantityText", 106, 349, 181, 27),
            Widget("AssetPane", "addtoWishList", 280, 321, 28, 28),
            Widget("JButton", "buildable_1_askfriends", 316, 324, 178, 42, "bluebuttonLarge"),
            Widget("JButton", "buildable_1_buy", 504, 324, 146, 42, "bluebuttonLarge"),
            Widget("JLabel", "weatherOnLabel", 86, 426, 190, 28),
            Widget("JButton", "weatherToggleBtn", 286, 418, 108, 46),
            Widget("JLabel", "weatherOffLabel", 404, 426, 190, 28));
        var doc = new XElement("AsWingUI", new XAttribute("name", "WeatherStation"),
            new XAttribute("packageName", "assets.flyfish"),
            new XElement("css", new XElement("link", "assets/css/main.css")), root);
        return Encoding.UTF8.GetBytes(doc.ToString(SaveOptions.DisableFormatting));
    }

    private static byte[] Icon(bool rain)
    {
        using var bitmap = new SKBitmap(64, 64);
        using var c = new SKCanvas(bitmap);
        c.Clear(SKColors.Transparent);
        using var p = new SKPaint { IsAntialias = true, StrokeCap = SKStrokeCap.Round };
        void Disc(int x, int y, int radius, string color)
        {
            p.Color = SKColor.Parse(color);
            c.DrawCircle(x, y, radius, p);
        }
        if (rain)
        {
            for (int j = 0; j < 2; j++)
            {
                string color = j == 0 ? "306495" : "EDF8FF";
                Disc(16, 29, 14 - j * 2, color);
                Disc(31, 22, 19 - j * 2, color);
                Disc(48, 29, 14 - j * 2, color);
                c.DrawRect(16, 26, 32, 17 - j * 2, p);
            }
            Disc(25, 15, 6, "FFFFFF");
            for (int x = 17; x <= 53; x += 12)
            {
                p.StrokeWidth = 5;
                p.Color = SKColor.Parse("1673B4");
                c.DrawLine(x, 48, x - 5, 57, p);
                p.StrokeWidth = 2;
                p.Color = SKColor.Parse("67E5FF");
                c.DrawLine(x, 48, x - 4, 55, p);
            }
        }
        else
        {
            for (int n = 0; n < 12; n++)
            {
                p.Color = SKColor.Parse("F28712");
                p.StrokeWidth = 5;
                c.DrawLine(32, 3, 32, 8, p);
                c.RotateDegrees(30, 32, 32);
            }
            Disc(32, 32, 20, "D46D0B");
            Disc(32, 31, 18, "FFB21E");
            Disc(32, 28, 15, "FFDE31");
            Disc(26, 22, 5, "FFF8AF");
        }
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
