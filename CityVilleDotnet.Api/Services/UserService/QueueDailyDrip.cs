using System.Data;
using System.Security.Cryptography;
using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.UserService;

// Game.2012.swf TQueueDailyDrip.perform calls UserService.queueDailyDrip(string).
// Local daily reward policy, not the retired Zynga email service.
public sealed class QueueDailyDrip(CityVilleDbContext context) : AmfService<QueueDailyDripRequest>
{
    public const string ClaimFlag = DailyRewardState.ClaimFlag;
    public static bool IsReservedFlag(string name) =>
        name.StartsWith("cvserver_", StringComparison.OrdinalIgnoreCase);

    public override async Task<ASObject> HandlePacket(QueueDailyDripRequest request, Guid playerId, CancellationToken ct)
    {
        var choice = request.RewardType;
        if (choice == "decline") return new CityVilleResponse();
        if (choice is not ("building" or "energy" or "mystery"))
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        // Reload authoritative state within a transaction; a previous request in the
        // same AMF batch may have loaded a partial player graph.
        context.ChangeTracker.Clear();
        await using var tx = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var player = await context.Set<Player>().AsSplitQuery()
            .Include(x => x.Flags)
            .Include(x => x.InventoryItems)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.EnergyModifier > 0))
            .FirstOrDefaultAsync(x => x.Id == playerId, ct)
            ?? throw new Exception("Player not found");

        var day = DailyRewardState.UtcDay();
        var alreadyClaimed = player.Flags.Any(f => f.Name == ClaimFlag && f.Value >= day);
        string granted = "already_claimed";
        if (!alreadyClaimed)
        {
            var selected = choice == "mystery" ? RandomNumberGenerator.GetInt32(3) : choice == "energy" ? 0 : 1;
            if (selected == 0)
            {
                player.AddEnergy(5);
                granted = "energy";
            }
            else if (selected == 1)
            {
                var added = false;
                foreach (var name in new[] { "material_wood", "material_nails", "material_permit" })
                {
                    if (GameSettingsManager.Instance.GetItem(name) is null) continue;
                    var before = player.CountInventoryItem(name);
                    player.AddItem(name);
                    added |= player.CountInventoryItem(name) > before;
                }
                if (!added) { player.AddEnergy(5); granted = "energy"; }
                else granted = "building";
            }
            else
            {
                // Mystery option may give a crew bonus; use energy if unavailable.
                const string name = "crew_bonus";
                var before = player.CountInventoryItem(name);
                if (GameSettingsManager.Instance.GetItem(name) is not null) player.AddItem(name);
                if (player.CountInventoryItem(name) > before) granted = "crew";
                else { player.AddEnergy(5); granted = "energy"; }
            }

            player.SetFlag(ClaimFlag, day);
            await context.SaveChangesAsync(ct);
        }

        await tx.CommitAsync(ct);
        return new CityVilleResponse().Data(new ASObject
        {
            ["claimed"] = !alreadyClaimed, ["reward"] = granted, ["claimDay"] = day
        }).GameData(new ASObject
        {
            ["energy"] = player.Energy, ["energyMax"] = player.EnergyMax,
            ["lastEnergyCheck"] = player.GetLastCheckEnergyTimestamp(),
            ["coins"] = player.Gold, ["xp"] = player.Xp, ["roll"] = player.RollCounter
        });
    }
}

public class QueueDailyDripRequest
{
    [AmfParam(0)] public string RewardType { get; set; } = string.Empty;
}
