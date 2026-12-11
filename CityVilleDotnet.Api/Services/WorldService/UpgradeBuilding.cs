using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class UpgradeBuilding(CityVilleDbContext context) : AmfService<UpgradeBuildingRequest>
{
    public override async Task<ASObject> HandlePacket(UpgradeBuildingRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.Collections).ThenInclude(x => x.Items)
            .Include(x => x.Coupons)
            .Include(x => x.SeenFlags)
            .Include(x => x.InventoryItems)
            .Include(x => x.Quests)
            .Include(x => x.PreyGroups)
            .Include(x => x.GlobalTableOverrides)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (player is null) throw new Exception("Player not found");

        var world = player.GetWorld();

        var obj = world.GetBuildingByCoord(request.Building.Position.X, request.Building.Position.Y, request.Building.Position.Z) ?? throw new Exception("Can't find building");
        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName);

        if (gameItem is null)
            throw new Exception($"Can't find game item for {obj.ItemName}");

        if (gameItem.Upgrade is null)
            throw new Exception("The game item doesn't contains upgrade item");

        // TODO: Check if crew members are purchased
        // TODO: Check requirements (population, ...)

        var requiredLevel = gameItem.Upgrade.GetRequiredLevel();

        if (requiredLevel > 0 && player.Level < requiredLevel)
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        var requiredUpgradeActions = gameItem.Upgrade.GetRequiredUpgradeActions();

        if (requiredUpgradeActions > 0 && (obj.UpgradeActionCount ?? 0) < requiredUpgradeActions)
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        // The cash upgrade of a hub goes through buyUpgradeBuildings
        var preyGroup = GameSettingsManager.Instance.GetPreyGroupByHubName(obj.ItemName);

        if (preyGroup is not null && player.GetNumPreysCaptured(preyGroup.Id) < gameItem.Upgrade.GetRequiredSpecialPrey())
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        var newItemName = gameItem.Upgrade.IsRandom ? player.RollUpgradeItemName(obj) : gameItem.Upgrade.Name;

        if (string.IsNullOrEmpty(newItemName) || GameSettingsManager.Instance.GetItem(newItemName) is null)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        // By default, upgrade mechanic has a gate linked with a gateName; sometimes not and use pre_upgrade as fallback
        var partnerBuild = obj.ClassName == BuildingClassType.PartnerBuild;
        // The marine tower declares UpgradeMechanic in SkyscraperWater_upgradeMechanics,
        // a named pack rather than inline mechanics. Its original material gate is pre_upgrade.
        var marineTower = obj.ClassName == BuildingClassType.Skyscraper &&
            obj.ItemName is "skyscraper_water_1" or "skyscraper_water_2" or "skyscraper_water_3" or "skyscraper_water_4" or "skyscraper_water_5";
        var upgradeGateName = gameItem.GetGameEventMechanic("upgrade")?.GateName ??
            (obj.ClassName == BuildingClassType.Municipal || marineTower ||
             (partnerBuild && gameItem.GetGates().Any(g => g.Name == "pre_upgrade")) ? "pre_upgrade" : null);
        var gateKeyCount = upgradeGateName is null ? 0 : gameItem.GetInventoryGateKeys(upgradeGateName).Count;

        if (marineTower && gateKeyCount == 0)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        if ((partnerBuild || marineTower) && upgradeGateName is not null)
        {
            // Feed/grind materials live in currentInventory. Validate before any mutation.
            var requiredItems = gameItem.GetInventoryGateKeys(upgradeGateName)
                .Where(k => k.Amount > 0)
                .GroupBy(k => k.Name);
            if (requiredItems.Any(g => player.CountInventoryItem(g.Key) < g.Sum(k => (long)k.Amount)))
                return new CityVilleResponse().Error(GameErrorType.InvalidState);

            // The final balloon stage has a sticky endUpgrade coupon. Do not fabricate it.
            var composite = gameItem.GetGates().FirstOrDefault(g => g.Name == upgradeGateName);
            var couponGates = gameItem.GetGates().Where(g => g.Type == "coupon" &&
                (g.Name == upgradeGateName || (composite?.Type == "composite" &&
                    composite.Keys.Any(k => k?.Name == g.Name))));
            if (couponGates.SelectMany(g => g.Keys).Any(k => k is not null && k.Amount > 0 && !player.HasCoupon(k.Name)))
                return new CityVilleResponse().Error(GameErrorType.InvalidState);
        }

        // No inventory gate, just remove the cash
        if (gateKeyCount == 0 && gameItem.Upgrade.CashCost is not null && preyGroup is null)
            player.RemoveCash(Convert.ToInt32(gameItem.Upgrade.CashCost));

        // If the item has an inventory gate, we remove the items
        if (upgradeGateName is not null)
        {
            foreach (var consumed in player.ConsumeInventoryGate(gameItem, upgradeGateName))
                context.Set<InventoryItem>().Remove(consumed);
        }

        obj.UpgradeBuilding(gameItem.GetFirstDeriveItem(gameItem), newItemName);
        player.HandleQuestsProgress("upgradeItemByName", itemName: gameItem.Name);
        player.RemoveObjectTableOverrides(obj.WorldFlatId);
        world.CalculatePopulation();

        // The client unlocks the hub level locally without always sending unlockHubGate
        if (preyGroup is not null)
            player.GetOrCreatePreyGroup(preyGroup.Id).UnlockGate(world.GetHubLevel(preyGroup));

        if (gameItem.Upgrade.MysteryCollectionManager is not null)
        {
            foreach (var consumed in player.GrantMysteryCollectibleToken(newItemName))
                context.Set<InventoryItem>().Remove(consumed);
        }

        player.GiveUpgradeRewards(gameItem.Upgrade?.Rewards?.Rewards ?? []);

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class UpgradeBuildingRequest
{
    [AmfParam(1)] public BuildingUpgradeBuildingRequest Building { get; set; } = new();
}

public class BuildingUpgradeBuildingRequest
{
    [AmfParam("position")] public PerformActionPositionRequest Position { get; set; } = new();
}