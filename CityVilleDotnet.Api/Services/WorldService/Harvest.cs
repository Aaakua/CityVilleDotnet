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
            .ThenInclude(x => x.Objects.Where(o => (o.X == request.Building.Position.X && o.Y == request.Building.Position.Y) || globalTableProviders.Contains(o.ItemName) || hubNames.Contains(o.ItemName) || o.ClassName == BuildingClassType.DockHouse || o.ClassName == BuildingClassType.Pier || o.EnergyModifier > 0))
            .ThenInclude(x => x.FranchiseLocation)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => (o.X == request.Building.Position.X && o.Y == request.Building.Position.Y) || globalTableProviders.Contains(o.ItemName) || hubNames.Contains(o.ItemName) || o.ClassName == BuildingClassType.DockHouse || o.ClassName == BuildingClassType.Pier || o.EnergyModifier > 0))
            .ThenInclude(x => x.Workers)
            .Include(x => x.InventoryItems)
            .Include(x => x.SeenFlags)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Masteries)
            .Include(x => x.GlobalTableOverrides)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.PreyGroups)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (user is null) throw new Exception("Player not found");

        var world = user.GetWorld();

        var obj = world.GetBuildingByCoord(request.Building.Position.X, request.Building.Position.Y, request.Building.Position.Z);
        if (obj is null)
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

            (coinYield, cashYield) = obj.Harvest(ServerUtils.GetActionTime(request.ClientEnqueueTime));
            secureRands = user.CollectDoobersRewards(itemName, coinMultiplier: coinMultiplier, premiumGoodsMultiplier: premiumGoodsMultiplier);

            if (obj.ClassName == BuildingClassType.HarvestableShip && contractName is not null)
                world.CountCruiseUpgradeActions(obj, contractName);
        }

        user.RollPreySpawns(world, baseItem, experiments);

        if (logger.IsEnabled(LogLevel.Debug))
            logger.LogDebug("Secure rands {Join}", string.Join(",", secureRands));
        logger.LogDebug("Secure rands {SecureRandsCount}", secureRands.Count);

        // Recount objectives only against the complete object set and quest history.
        // The initial filtered query is deliberately small for ordinary harvests.
        if (user.Quests.Any(q=>q.QuestType==QuestType.Active))
        {
            await context.Entry(world).Collection(w=>w.Objects).Query().LoadAsync(cancellationToken);
            await context.Entry(user).Collection(p=>p.Quests).Query().LoadAsync(cancellationToken);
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
}