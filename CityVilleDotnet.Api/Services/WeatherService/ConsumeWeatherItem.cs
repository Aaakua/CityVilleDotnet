using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WeatherService;

// Compatibility with the upstream umbrella-help RPC, not a general weather scheduler.
// The real 2012 station click may use a different dialog/transaction.
public sealed class ConsumeWeatherItem(CityVilleDbContext context) : AmfService
{
    internal const string Umbrella = "material_weather_umbrellas";
    internal const string RainNpc = "NPC_rainman_1";
    internal const string RainModifiers = "rainHelperTable";

    public override async Task<ASObject> HandlePacket(object[] @params, Guid playerId, CancellationToken cancellationToken)
    {
        var settings = GameSettingsManager.Instance;
        var modifiers = settings.GetItem(RainNpc)?.RandomModifiersList.FirstOrDefault(m => m.Name == RainModifiers)?.Modifiers;
        // Fail closed before taking an item when the original reward definition is missing.
        if (modifiers is null || modifiers.Count == 0 ||
            modifiers.Any(m => string.IsNullOrEmpty(m.TableName) || settings.GetRandomModifier(m.TableName) is null))
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        var player = await context.Set<Player>().AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType)).ThenInclude(x => x.Objects)
            .Include(x => x.InventoryItems)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .Include(x => x.Collections).ThenInclude(x => x.Items)
            .Include(x => x.GlobalTableOverrides)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        if (!player.HasItem(Umbrella))
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        var removed = player.RemoveItem(Umbrella);
        if (removed is not null) context.Set<InventoryItem>().Remove(removed);
        var rolls = player.CollectDoobersRewards(RainNpc, modifiersName: RainModifiers, energyActionPack: false);
        player.HandleQuestsProgress("giveWeatherItem", className: "showers");
        await context.SaveChangesAsync(cancellationToken);
        return new CityVilleResponse().Data(new ASObject { ["secureRands"] = AmfConverter.Convert(rolls) });
    }
}
