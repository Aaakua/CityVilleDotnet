using SkiaSharp;

namespace CityVilleDotnet.Api.Middleware;

// Only requests without their own file or local art reach this adapter.
internal sealed record NoticeSprite(string Source, int SourceWidth, int SourceHeight, int Width, int Height, int Frames = 1)
{
    private static NoticeSprite Station(int level) =>
        new($"/assets/train/trainstation/train_station_{level}_upgrade/train_station_{level}_upgrade_icon.png", 75, 75, 64, 64);

    public static NoticeSprite? Find(string path) => path switch
    {
        "/assets/toaster/edgar.png" => new("/assets/dialogs/toaster_edgar.png", 66, 83, 66, 83),
        "/assets/dialogs/toasterSam.png" => new("/assets/missions/citysam_94.png", 94, 132, 94, 94),
        "/assets/dialogs/toaster_Sam2.png" => new("/assets/missions/citysam02_94.png", 94, 132, 94, 94),
        "/assets/dialogs/toaster_architect.png" => new("/assets/missions/architect_94.png", 94, 132, 94, 94),
        "/assets/missions/TrainNew_icon.png" => new("/assets/missions/generic_train_icon.png", 64, 64, 64, 64),
        "/assets/missions/build_train1_station_icon.png" or "/assets/missions/train2_station1_icon.png" => Station(2),
        "/assets/missions/build_train2_station_icon.png" or "/assets/missions/train2_station2_icon.png" => Station(3),
        "/assets/dialogs/train/train_quest_60x82.png" => new("/assets/dialogs/train/train_quest.png", 128, 64, 120, 82, Frames: 2),
        _ => null
    };

    public byte[]? Render(string root)
    {
        using var source = CatalogPortrait.Decode(root, Source);
        if (source is null || source.Width != SourceWidth || source.Height != SourceHeight)
            return null;

        using var result = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
        if (Frames == 2)
        {
            // trainMQ has two 60x82 cells. Fit each 64x64 signal independently.
            for (var i = 0; i < 2; i++)
                canvas.DrawBitmap(source, SKRect.Create(i * 64, 0, 64, 64), SKRect.Create(i * 60, 11, 60, 60), sampling);
        }
        else if (SourceHeight > Height && SourceWidth == Width)
        {
            // Quest portraits include the torso below the square notification window.
            canvas.DrawBitmap(source, SKRect.Create(0, 0, SourceWidth, SourceHeight), sampling);
        }
        else
        {
            canvas.DrawBitmap(source, SKRect.Create(0, 0, Width, Height), sampling);
        }
        using var image = SKImage.FromBitmap(result);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
