using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using FluorineFx;

namespace CityVilleDotnet.Api.Services.UserService;

// These legacy commands prepare a feed dialog before the player confirms it.
// They do not publish to Facebook, award goods or advance quests.
internal sealed class StreamPublish : AmfService
{
    public override Task<ASObject> HandlePacket(object[] @params, Guid playerId, CancellationToken cancellationToken)
        => Task.FromResult(LocalFeedDraft.Build(@params, false));
}

internal sealed class SuperStreamPublish : AmfService
{
    public override Task<ASObject> HandlePacket(object[] @params, Guid playerId, CancellationToken cancellationToken)
        => Task.FromResult(LocalFeedDraft.Build(@params, true));
}

internal static class LocalFeedDraft
{
    public static ASObject Build(object[] args, bool super)
    {
        if (args.Length < 5 || args[0] is not string type || string.IsNullOrWhiteSpace(type) || type.Length > 160)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);
        var fields = args[1] as ASObject;
        string Text(string key, int max)
        {
            if (fields is null || !fields.TryGetValue(key, out var value) || value is not string text) return "";
            return text.Length > max ? text[..max] : text;
        }
        var title = Text("title", 160);
        var description = Text("description", 1000);
        var message = args.Length > 6 && args[6] is string m ? m[..Math.Min(m.Length,1000)] :
            super && args.Length > 5 && args[5] is string sm ? sm[..Math.Min(sm.Length,1000)] : "";
        var result = new ASObject
        {
            ["attachment"] = new ASObject
            {
                ["name"] = string.IsNullOrWhiteSpace(title) ? type : title,
                ["title"] = string.IsNullOrWhiteSpace(title) ? type : title,
                ["description"] = description,
                ["media"] = new object[] { new ASObject { ["type"] = "image", ["src"] = "/blank.png", ["href"] = "/Game" } },
                ["href"] = "/Game"
            },
            ["action_link"] = new ASObject { ["text"] = "CityVille", ["href"] = "/Game" },
            ["target_id"] = "",
            ["user_message_prompt"] = "",
            ["auto_publish"] = false,
            ["message"] = message,
            ["local_viral_type"] = type
        };
        if (super) result["lastSuperFeedPostError"] = (double)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return new CityVilleResponse().Data(result);
    }
}
