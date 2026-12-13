using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Pages;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class Harvest(CityVilleDbContext context, ILogger<Harvest> logger, IConfiguration configuration) : AmfService<HarvestRequest>
{
    public override async Task<ASObject> HandlePacket(HarvestRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        if (request.Building?.Position is null)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        var globalTableProviders = GameSettingsManager.Instance.GetGlobalTableProviders();
        var hubNames = GameSettingsManager.Instance.GetPreyGroups().SelectMany(x => x.GetHubNames()).ToList();
        var experiments = (configuration.GetSection("experiments").Get<List<Experiment>>() ?? []).ToDictionary(x => x.Name, x => x.Variant);

        var user = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => (o.X == request.Building.Position.X && o.Y == request.Building.Position.Y) || globalTableProviders.Contains(o.ItemName) || hubNames.Contains(o.ItemName) || o.ClassName == BuildingClassType.DockHouse || o.ClassName == BuildingClassType.Pier || o.EnergyModifier > 0 || o.ActivationTime != null || o.InactiveTime != null))
            .ThenInclude(x => x.FranchiseLocation)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => (o.X == request.Building.Position.X && o.Y == request.Building.Position.Y) || globalTableProviders.Contains(o.ItemName) || hubNames.Contains(o.ItemName) || o.ClassName == BuildingClassType.DockHouse || o.ClassName == BuildingClassType.Pier || o.EnergyModifier > 0 || o.ActivationTime != null || o.InactiveTime != null))
            .ThenInclude(x => x.Workers)
            .Include(x => x.InventoryItems)
            .Include(x => x.SeenFlags)
            .Include(x => x.Quests)
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Masteries)
            .Include(x => x.GlobalTableOverrides)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.PreyGroups)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (user is null) throw new Exception("Player not found");

        var world = user.GetWorld();

        var pos = request.Building.Position;
        var candidates = world.Objects.Where(o => o.StoredInId is null && !o.Deleted &&
            o.X == pos.X && o.Y == pos.Y && (o.Z ?? 0) == pos.Z).ToArray();
        if (candidates.Length != 1)
            return new CityVilleResponse().Error(GameErrorType.ForceReload);
        var obj = candidates[0];
        if (request.Building.Id > 0 && obj.WorldFlatId != request.Building.Id && obj.TempId != request.Building.Id)
            return new CityVilleResponse().Error(GameErrorType.ForceReload);

        var itemName = obj.GetItemName();

        if (string.IsNullOrWhiteSpace(itemName))
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        var gameItem = GameSettingsManager.Instance.GetItem(itemName);

        if (gameItem is null)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        var baseItem = GameSettingsManager.Instance.GetItem(obj.ItemName);
        if (baseItem is null)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        var className = obj.GetClassName();

        var isFranchiseHarvest = obj.IsFranchiseSupplied();

        if (obj.Deleted || obj.StoredInId is not null || (!isFranchiseHarvest && !obj.CanHarvest()))
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        // A queued harvest from before the current timed cycle must not collect
        // that cycle. Compare the original seconds, not the clamped timestamp:
        // the clamp could make an old replay look newer. Business/franchise
        // supplies use different readiness rules and are intentionally excluded.
        if (!isFranchiseHarvest && !className.IsBusiness() &&
            obj.State is WorldObjectState.Planted or WorldObjectState.Grown &&
            obj.PlantTime is { } planted && request.ClientEnqueueTime is > 0 &&
            request.ClientEnqueueTime.Value <= Math.Floor(planted / 1000d))
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        if (!isFranchiseHarvest && !obj.IsTaxiReady && gameItem.EnergyCost?.Harvest is not null)
        {
            if (!int.TryParse(gameItem.EnergyCost.Harvest, out var cost) || cost < 0)
                return new CityVilleResponse().Error(GameErrorType.InvalidData);
            if (cost > 0) user.RemoveEnergy(cost);
        }

        var contractName = obj.ContractName;
        var hasContract = obj.ContractName is not null;

        int coinYield;
        int cashYield;
        List<int> secureRands;

        if (isFranchiseHarvest)
        {
            (coinYield, cashYield) = obj.HarvestFranchise(user.Level);
            secureRands = user.CollectDoobersRewards(itemName, modifierGroupName: "franchise");
        }
        else
        {
            var coinMultiplier = className.IsBusiness() ? Math.Max(obj.Visits ?? 0, 1) : 1;

            var premiumGoodsMultiplier = 1.0;
            var workerBonus = gameItem.GetWorkerHarvestBonus();

            if (workerBonus?.Field == "premium_goods" && obj.Workers.Count > 0)
                premiumGoodsMultiplier += obj.Workers.Count * workerBonus.PercentModifier / 100.0;

            // The original National Park HQ has 1–2.3 second cycles. Backdating
            // its next cycle by up to 60 seconds can make it immediately ready.
            // Keep the original XML duration and rewards; start the next cycle
            // at server receipt, not an earlier queued client timestamp.
            var park = obj.ItemName is "mun_national_park_hq_1" or "mun_national_park_hq_2" or
                "mun_national_park_hq_3" or "mun_national_park_hq_4";
            var nextCycle = park ? ServerUtils.GetCurrentTime() : ServerUtils.GetActionTime(request.ClientEnqueueTime);
            (coinYield, cashYield) = obj.Harvest(nextCycle);
            secureRands = user.CollectDoobersRewards(itemName, coinMultiplier: coinMultiplier, premiumGoodsMultiplier: premiumGoodsMultiplier);

            if (obj.ClassName == BuildingClassType.HarvestableShip && contractName is not null)
                world.CountCruiseUpgradeActions(obj, contractName);
        }

        user.RollPreySpawns(world, baseItem, experiments);

        if (logger.IsEnabled(LogLevel.Debug))
            logger.LogDebug("Secure rands {Join}", string.Join(",", secureRands));
        logger.LogDebug("Secure rands {SecureRandsCount}", secureRands.Count);

        // Recount objectives only against the complete object set; quest history was loaded above.
        // The initial filtered query is deliberately small for ordinary harvests.
        if (user.Quests.Any(q=>q.QuestType==QuestType.Active))
        {
            await context.Entry(world).Collection(w=>w.Objects).Query().LoadAsync(cancellationToken);
            user.RefreshPowerTimers();
        }

        // Mastery is part of this harvest; count it before recalculating snapshot objectives.
        if ((obj.ClassName == BuildingClassType.Plot || hasContract) && gameItem.HasMasteries())
            user.IncrementMastery(gameItem.Name);

        user.HandleQuestsProgress("harvestByClass", className: className.ToString());
        user.HandleQuestsProgress("harvestByKeyword", itemName: itemName); 
        user.HandleQuestsProgress("harvestResidenceByName", itemName: obj.ItemName);
        user.HandleQuestsProgress("harvestResidenceByRegEx", itemName: obj.ItemName);
        user.HandleQuestsProgress("harvestItemByName", itemName: obj.ItemName);

        if (contractName is not null)
        {
            user.HandleQuestsProgress("harvestContractByName", itemName: contractName);
        }

        if (obj.ClassName == BuildingClassType.Plot || hasContract)
        {
            user.HandleQuestsProgress("harvestPlotByName", itemName: itemName);

        }

        if (obj.ClassName == BuildingClassType.Business)
        {
            user.HandleQuestsProgress("harvestBusinessByName", itemName: itemName);
            user.HandleQuestsProgress("harvestBusinessByClass", className: className.ToString());
            user.HandleQuestsProgress("harvestBusinessByKeyword", itemName: itemName);
        }

        user.RefreshEnergyBonusObjectives();
        if (user.HasActiveGlassFactoryQuest())
            user.RefreshGlassFactoryObjectives();

        var objectPopulation = gameItem.Population?.Min ?? -1;
        var worldPopulation = world.GetCurrentPopulation();

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse().MetaData(new ASObject { ["QuestComponent"] = AmfConverter.Convert(user.Quests.ToQuestComponent()) }).Data(new ASObject
        {
            ["retCoinYield"] = coinYield,
            ["retCashYield"] = cashYield,
            ["secureRands"] = AmfConverter.Convert(secureRands),
            ["objectPopulation"] = objectPopulation,
            ["worldPopulation"] = worldPopulation
        });
    }
}

public class HarvestRequest
{
    [AmfParam(1)] public BuildingHarvestRequest Building { get; set; } = new();
    [AmfParam(2)] public long? ClientEnqueueTime { get; set; }
}

public class BuildingHarvestRequest
{
    [AmfParam("position")] public PerformActionPositionRequest Position { get; set; } = new();
    [AmfParam("id")] public int Id { get; set; }
}