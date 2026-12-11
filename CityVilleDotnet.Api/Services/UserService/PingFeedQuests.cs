using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.UserService;

internal sealed class PingFeedQuests(CityVilleDbContext context, ILogger<PingFeedQuests>? logger = null) : AmfService
{
    public override async Task<ASObject> HandlePacket(object[] @params, Guid playerId, CancellationToken cancellationToken)
    {
        var user = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Quests)
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.CrewMembers)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.Slots)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.MapRects)
            .Include(x => x.Masteries)
            .Include(x => x.InventoryItems)
            .Include(x => x.Cars)
            .Include(x => x.CraftingParts)
            .Include(x => x.Franchises)
            .ThenInclude(x => x.Locations)
            .Include(x => x.SeenFlags)
            .Include(x => x.Coupons)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        // Read-only diagnostic for the reported recurring completion dialog. No player identifiers.
        void LogElectricQuest(string stage)
        {
            foreach (var q in user.Quests.Where(q => q.Name == "qf_electric_company"))
                logger?.LogInformation("Electric quest {Stage}: state={State}, progress={Progress}, purchased={Purchased}, world={World}",
                    stage, q.QuestType, string.Join(",", q.Progress), string.Join(",", q.Purchased), user.LastPlayedWorldType);
        }
        LogElectricQuest("before");
        context.Set<InventoryItem>().RemoveRange(user.ConsumeQuestInitItems());
        user.HandleQuestsProgress("");
        context.Set<InventoryItem>().RemoveRange(user.CheckCompletedQuests());

        await context.SaveChangesAsync(cancellationToken);
        LogElectricQuest("persisted");

        return new CityVilleResponse().MetaData(new ASObject
        {
            ["QuestComponent"] = AmfConverter.Convert(user.Quests.ToQuestComponent())
        });
    }
}