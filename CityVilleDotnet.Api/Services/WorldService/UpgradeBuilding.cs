using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class UpgradeBuilding(CityVilleDbContext context) : AmfService<UpgradeBuildingRequest>
{
    public override async Task<ASObject> HandlePacket(UpgradeBuildingRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        if (request.Building?.Position is null)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.CrewMembers)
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

        var obj = world.GetBuildingByCoord(request.Building.Position.X, request.Building.Position.Y, request.Building.Position.Z);
        if (obj is null) return new CityVilleResponse().Error(GameErrorType.ForceReload);
        if (request.Building.Id > 0 && ((request.Building.Id != obj.WorldFlatId && request.Building.Id != obj.TempId) ||
            world.Objects.Count(o => o.WorldFlatId == request.Building.Id || o.TempId == request.Building.Id) != 1))
            return new CityVilleResponse().Error(GameErrorType.ForceReload);
        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName);

        if (gameItem is null)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        var whaleStage = gameItem.GetWhaleRescueStage();
        if (whaleStage == 8 || obj.Deleted || obj.StoredInId is not null)
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        if (gameItem.Upgrade is null)
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        // Town hall upgrades reuse the existing staff. A crew gate has no inventory
        // keys, but this does not make it a cash upgrade (a separate RPC).
        var townHall = obj.ItemName is "mun_townhall" or "mun_townhall_2";
        if (townHall)
        {
            var expected = obj.ItemName == "mun_townhall" ? "mun_townhall_2" : "mun_townhall_3";
            var gates = gameItem.GetGates().Where(g => g.Name == "pre_upgrade").ToArray();
            if (obj.ClassName != BuildingClassType.Municipal || gameItem.Upgrade.Name != expected ||
                gates.Length != 1 || gates[0].Type != "crew" || gates[0].Keys.Count != 1 ||
                gates[0].Keys[0] is not { Name: "required_crew", Amount: > 0 } staff ||
                !int.TryParse(gameItem.Upgrade.Requirements?.GetValue("population"), out var minimum) || minimum <= 0)
                return new CityVilleResponse().Error(GameErrorType.InvalidData);
            if (world.GetCurrentPopulation() < minimum || obj.CrewMembers.Count < staff.Amount)
                return new CityVilleResponse().Error(GameErrorType.InvalidState);
        }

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

        // Material rescue uses the sequential gate, never the generic cash-only
        // fallback. The explicit paid-upgrade RPC is separate.
        if (whaleStage > 0)
        {
            if (gameItem.GetWhaleRescueBuildKey() is not { } rescueKey ||
                gameItem.Upgrade.IsRandom ||
                gameItem.Upgrade.Name != $"deco_whale_rescue_mama_{whaleStage+1}")
                return new CityVilleResponse().Error(GameErrorType.InvalidData);

            if (whaleStage <= 6)
            {
                if (player.CountInventoryItem(rescueKey.Name) < rescueKey.Amount)
                    return new CityVilleResponse().Error(GameErrorType.InvalidState);
            }
            else if (world.Objects.Where(o => o.ItemName == "deco_whale_rescue_baby" && o.StoredInId is null && !o.Deleted).Select(o => o.WorldFlatId).Distinct().Count() < rescueKey.Amount)
                return new CityVilleResponse().Error(GameErrorType.InvalidState);
        }

        // By default, upgrade mechanic has a gate linked with a gateName; sometimes not and use pre_upgrade as fallback
        var partnerBuild = obj.ClassName == BuildingClassType.PartnerBuild;
        var upgradeGateName = whaleStage is >= 1 and <= 6 ? "build" : whaleStage == 7 ? null : gameItem.GetGameEventMechanic("upgrade")?.GateName ??
            (obj.ClassName == BuildingClassType.Municipal ||
             (partnerBuild && gameItem.GetGates().Any(g => g.Name == "pre_upgrade")) ? "pre_upgrade" : null);
        if (upgradeGateName is not null && !gameItem.HasValidUpgradeGateGraph(upgradeGateName))
            return new CityVilleResponse().Error(GameErrorType.InvalidData);
        // The original sign uses an explicit pre_upgrade inventory gate at every
        // nonterminal stage. Never turn a lost inherited gate into a 9999 cash charge.
        if (obj.ClassName == BuildingClassType.CitySign &&
            (obj.ItemName == "citySign_2x12" || obj.ItemName is "citySign_2x12_lvl2" or "citySign_2x12_lvl3" or "citySign_2x12_lvl4" or "citySign_2x12_lvl5"))
        {
            var stage = obj.ItemName == "citySign_2x12" ? 1 : obj.ItemName[^1]-'0';
            if (stage == 5) return new CityVilleResponse().Error(GameErrorType.InvalidState);
            var gates = gameItem.GetGates().Where(g => g.Name == "pre_upgrade").ToArray();
            if (gates.Length != 1 || gates[0].Type != "upgrade_inventory" || gates[0].Keys.Count != 4 ||
                gates[0].Keys.Any(k => k is null || string.IsNullOrWhiteSpace(k.Name) || k.Amount <= 0) ||
                gates[0].Keys.OfType<CityVilleDotnet.Common.Settings.GameSettings.GateKey>().Select(k => k.Name).Distinct(StringComparer.Ordinal).Count() != 4 ||
                gameItem.Upgrade.IsRandom || gameItem.Upgrade.Name != $"citySign_2x12_lvl{stage+1}")
                return new CityVilleResponse().Error(GameErrorType.InvalidData);
            upgradeGateName = "pre_upgrade";
        }
        var gateKeyCount = upgradeGateName is null ? 0 : gameItem.GetInventoryGateKeys(upgradeGateName).Count;

        if (partnerBuild && upgradeGateName is not null)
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

        // Validate material consumption and price before rolling a random
        // upgrade or changing any tracked state.
        if (upgradeGateName is not null && !player.CanConsumeInventoryGate(gameItem, upgradeGateName))
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        int? cashCost = null;
        if (!townHall && whaleStage == 0 && gateKeyCount == 0 && gameItem.Upgrade.CashCost is { } price && preyGroup is null)
        {
            if (!int.TryParse(price, out var parsed) || parsed < 0)
                return new CityVilleResponse().Error(GameErrorType.InvalidData);
            cashCost = parsed;
        }

        var newItemName = gameItem.Upgrade.IsRandom ? player.RollUpgradeItemName(obj) : gameItem.Upgrade.Name;

        if (string.IsNullOrEmpty(newItemName) || (!gameItem.Upgrade.IsRandom && newItemName == obj.ItemName) || GameSettingsManager.Instance.GetItem(newItemName) is not { } targetItem ||
            (obj.ClassName == BuildingClassType.Business && targetItem.CommodityRequired is not >= 0))
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        if (cashCost is { } cost)
            player.RemoveCash(cost);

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

        player.RefreshCitySignObjective();
        player.RefreshGlassFactoryObjectives();
        player.RefreshEnergyBonusObjectives();
        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse().MetaData(new ASObject
        {
            ["QuestComponent"] = AmfConverter.Convert(player.Quests.ToQuestComponent())
        });
    }
}

public class UpgradeBuildingRequest
{
    [AmfParam(1)] public BuildingUpgradeBuildingRequest Building { get; set; } = new();
}

public class BuildingUpgradeBuildingRequest
{
    [AmfParam("position")] public PerformActionPositionRequest Position { get; set; } = new();
    [AmfParam("id")] public int Id { get; set; }
}