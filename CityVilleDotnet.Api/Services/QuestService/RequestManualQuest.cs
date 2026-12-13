using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.QuestService;

internal sealed class RequestManualQuest(CityVilleDbContext context, ILogger<RequestManualQuest> logger) : AmfService
{
    public override async Task<ASObject> HandlePacket(object[] @params, Guid playerId, CancellationToken cancellationToken)
    {
        if (@params is not { Length: > 0 })
            return GatewayService.CreateEmptyResponse();

        if (@params[0] is not string questName || string.IsNullOrWhiteSpace(questName))
            return new CityVilleResponse().Data(new ASObject { { "questStarted", 0 } });

        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Quests)
            .Include(x => x.InventoryItems)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType)).ThenInclude(w => w.Objects)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (player is null)
            throw new Exception("Player not found");

        if (player.Quests.Any(x => x.Name == questName))
            return new CityVilleResponse().Data(new ASObject { { "questStarted", 0 } }).MetaData(new ASObject
            { ["QuestComponent"] = AmfConverter.Convert(player.Quests.ToQuestComponent()) });

        var quest = QuestSettingsManager.Instance.GetItem(questName);

        if (quest is null)
        {
            logger.LogError("Quest {QuestName} not found", questName);
            return new CityVilleResponse().Data(new ASObject { { "questStarted", 0 } });
        }

        if (quest.RequiredLevel is not null && player.Level < quest.RequiredLevel ||
            quest.RequiredPopulation is not null && player.GetWorld().Population < quest.RequiredPopulation)
            return new CityVilleResponse().Data(new ASObject { { "questStarted", 0 } });

        if (!player.StartQuest(quest))
            return new CityVilleResponse().Data(new ASObject { { "questStarted", 0 } });

        player.RefreshPowerTimers();
        player.RefreshEnergyBonusObjectives();
        player.RefreshGlassFactoryObjectives();
        await context.SaveChangesAsync(cancellationToken);

        logger.LogDebug("Started new quest {QuestName}", questName);

        var quests = new ASObject
        {
            { "QuestComponent", AmfConverter.Convert(player.Quests.ToQuestComponent()) }
        };

        return new CityVilleResponse().Data(new ASObject { { "questStarted", 1 } }).MetaData(quests);
    }
}