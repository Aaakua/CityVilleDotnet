using System.Security.Cryptography;

namespace CityVilleDotnet.Api.Middleware;

// Some Flash cache exports repeated consecutive download buffers. Both digests
// must match before any bytes are served. A replaced original bypasses this path.
public sealed class CachedImageRecovery(RequestDelegate next, IWebHostEnvironment env)
{
    private sealed record Repair(string Input, string Output, int Size, int Copies, string? Alternate = null);
    private static readonly Dictionary<string, Repair> Repairs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/assets/NPC/Announcer_GovRun/deco_oceanbillboard_SW_Anim_99x88.png"] = new(
            "3d61ade96d63cdbcf4c622ad7663ca230e75a457baacd45054eaea68783a8ed7",
            "095377b28dc95f039dc3309f5ab97042db755f5e078169aa937e315af78b7552", 35624, 3),
        ["/assets/NPC/Announcer_GovRun/deco_rivalgovernor_teaser_anim_ALL_60x96.png"] = new(
            "f0c28bde868f6a176f44288d33cc3cbd41dbedde9451b5ea924dd6c5138d98ae",
            "907164a9cf3b79c8928b6a528ce4a350e0af86b05e67aa61c04ab00cdc9873ed", 37007, 3),
        ["/assets/announcements/announce_communitypool.png"] = new(
            "7ff0212d28f8251c78f94deefd9ed7534bbc168f3467db9dc7e722142945a174",
            "40885c6d1d603952b37dc9e10332d8281cbefb5c042249671c3e9947693b8720", 112040, 2),
        ["/assets/announcements/announce_farming.png"] = new(
            "b62e0f13b45cac41ddc5830ceab2f113841c5bbf1778de8edfd54a78db805c4c",
            "0b87a968a33fba7df499f93a02cfa27557fc8f686f6eb02eaa40272fb9859993", 36805, 3),
        ["/assets/announcements/announce_milkplant.png"] = new(
            "d0338254f010b33b8f31844bc216fc72a547d7c583e4617c4519805c1e826f99",
            "97a15410da261fa4560c628b9514f08bfd615e05baf3f5a8b086db4eb7f7e7d9", 28848, 2),
        ["/assets/hashed/2c4a12fdddd7625f19f1b92398bedad6.png"] = new(
            "f78123ecdf4e7cb7030346fd124ed2525f009aa984b0e3852d1ff09164f62ab7",
            "907164a9cf3b79c8928b6a528ce4a350e0af86b05e67aa61c04ab00cdc9873ed", 37007, 3),
        ["/assets/hashed/3f1a07dc069824ce9087e4dcb136c3d4.png"] = new(
            "6ba39e88f8176bc9e64d09e850c7b43e1aa1690b33a39ce4ecb02d62557fed0a",
            "40885c6d1d603952b37dc9e10332d8281cbefb5c042249671c3e9947693b8720", 112040, 2),
        ["/assets/hashed/5ea318e87ff0d05e6c6e5466e7b3cd28.png"] = new(
            "68a0fe0a5015f5d63b3c4ee18b958270a67e8d76b865a50064639e2a66c2ca27",
            "107410b98350095388e3fa394dc727ad12a097fd55bde9acde974841a5265dc1", 13173, 2, "assets/NPC/NPC_cops/npc_copwalk_anim_30_SW_25x40.png"),
        ["/assets/hashed/6ce0fc57c075206ab0cfa014ebabfe9d.png"] = new(
            "fbdc8e739e87f251a22646adf4151417e72bb191cf843f6db645b79d6b1d27cb",
            "0b87a968a33fba7df499f93a02cfa27557fc8f686f6eb02eaa40272fb9859993", 36805, 3),
        ["/assets/hashed/9d722354018248936885b15e4c1b5813.png"] = new(
            "c387590175d292c84d5aeb74ff1dc2cd83502c32fe051a6b306fd6616f3f248a",
            "095377b28dc95f039dc3309f5ab97042db755f5e078169aa937e315af78b7552", 35624, 3),
        ["/assets/hashed/d3bf1c95b20fbb88195a14db8c22917a.png"] = new(
            "bfe740b15d3711a16385c54fd8fd54594ba18cf5c0eaeb3190b5421fb554cd95",
            "5d1638ed94d213e3e0583bb63e2c4eaa4b8f7a77051e64c75a5a494d9fc0a3c2", 99880, 2, "assets/announcements/announce_mall.png"),
        ["/assets/hashed/dec03cb583b4de84f8b7c7a00e9f47fa.png"] = new(
            "0ac35aa806f74cedc77216f5a11a6ec70584b1bff197308a6ed4897730b55914",
            "97a15410da261fa4560c628b9514f08bfd615e05baf3f5a8b086db4eb7f7e7d9", 28848, 2),
        ["/assets/power_station/energy_infographic.png"] = new(
            "9ed92111c3a2516aa6740d4c35b14676afcda5a18317a20a8fdc0aca877de19d",
            "b52b63dea44db2c3629fd98d1dfaf923e36e90ee4d7bf0553e2d7f33b51c0604", 39503, 0),
    };

    public async Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        if ((HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)) &&
            Repairs.TryGetValue(request.Path.Value ?? "", out var spec))
        {
            var file = env.WebRootFileProvider.GetFileInfo(request.Path.Value!.TrimStart('/'));
            if (file.PhysicalPath is { } path && file.Exists && file.Length is > 0 and < 250000)
            {
                var bytes = await File.ReadAllBytesAsync(path, request.HttpContext.RequestAborted);
                var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
                // Docker may already mount the JPEG at a path ending in .png.
                var mounted = spec.Copies == 0 && hash == spec.Output;
                if (mounted || hash == spec.Input)
                {
                    var restored = mounted ? bytes : await Recover(bytes, spec, context.RequestAborted);
                    if (restored != null && Convert.ToHexStringLower(SHA256.HashData(restored)) == spec.Output)
                    {
                        var response = context.Response;
                        response.ContentType = spec.Copies == 0 ? "image/jpeg" : "image/png";
                        response.ContentLength = restored.Length;
                        response.Headers.CacheControl = "no-store";
                        response.Headers["X-CityVille-Asset"] = "cache-recovered";
                        if (!HttpMethods.IsHead(request.Method))
                            await response.Body.WriteAsync(restored, context.RequestAborted);
                        return;
                    }
                }
            }
        }
        await next(context);
    }

    private async Task<byte[]?> Recover(byte[] input, Repair spec, CancellationToken token)
    {
        if (spec.Alternate != null)
        {
            var other = env.WebRootFileProvider.GetFileInfo(spec.Alternate);
            if (!other.Exists || other.PhysicalPath == null || other.Length != spec.Size + 1) return null;
            var bytes = await File.ReadAllBytesAsync(other.PhysicalPath, token);
            return bytes[..spec.Size]; // omit the cache terminator
        }
        if (spec.Copies == 0) return input[113..(113 + spec.Size)]; // embedded JPEG
        using var output = new MemoryStream(spec.Size);
        var offset = 0;
        for (var block = 2048; output.Length < spec.Size; block *= 2)
        {
            // Community pool switched buffer size mid-transfer.
            if (offset == 126976 && spec.Size == 112040)
            {
                output.Write(input, offset, 10099);
                output.Write(input, 145722, 38453);
                break;
            }
            var length = Math.Min(block, spec.Size - (int)output.Length);
            output.Write(input, offset, length);
            offset += block * spec.Copies;
        }
        return output.ToArray();
    }
}