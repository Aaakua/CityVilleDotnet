using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class BuyUpgradeBuildings(CityVilleDbContext context) : AmfService<BuyUpgradeBuildingsRequest>
{
    public override async Task<ASObject> HandlePacket(BuyUpgradeBuildingsRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .Include(x => x.InventoryItems)
            .Include(x => x.SeenFlags)
            .Include(x => x.Quests)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (player is null) throw new Exception("Player not found");

        var world = player.GetWorld();
        if (request.Params is not { Length: > 0 } || request.Params[0] is not { Length: > 0 and <= 50 } ids || ids.Distinct().Count() != ids.Length)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);
        var buildings = ids.Select(world.GetBuildingByClientId).ToList();
        if (buildings.Select(obj => obj.Id).Distinct().Count() != buildings.Count)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        if (buildings.Any(obj => obj.StoredInId is not null || obj.Deleted))
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        // The existing RPC charges once per batch. Require a coherent configured
        // price; never price a heterogeneous batch from its first object alone.
        int? batchPrice = null;
        foreach (var obj in buildings)
        {
            var upgrade = GameSettingsManager.Instance.GetItem(obj.ItemName)?.Upgrade;
            if (upgrade is null || upgrade.CashCost is null)
                return new CityVilleResponse().Error(GameErrorType.InvalidState);
            if (upgrade.IsRandom || string.IsNullOrEmpty(upgrade.Name) || upgrade.Name == obj.ItemName ||
                GameSettingsManager.Instance.GetItem(upgrade.Name) is not { } target ||
                (obj.ClassName == BuildingClassType.Business && target.CommodityRequired is null or < 0) ||
                !int.TryParse(upgrade.CashCost, out var cost) || cost < 0 ||
                (batchPrice.HasValue && batchPrice.Value != cost))
                return new CityVilleResponse().Error(GameErrorType.InvalidData);
            batchPrice = cost;
        }

        player.RemoveCash(batchPrice!.Value);

        var results = new List<object>();

        foreach (var obj in buildings)
        {
            var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");

            if (gameItem.Upgrade?.Name is null || gameItem.Upgrade.IsRandom)
                return new CityVilleResponse().Error(GameErrorType.InvalidState);

            obj.UpgradeBuilding(gameItem.GetFirstDeriveItem(gameItem), gameItem.Upgrade.Name);
            player.HandleQuestsProgress("upgradeItemByName", itemName: gameItem.Name);
            player.GiveUpgradeRewards(gameItem.Upgrade.Rewards?.Rewards ?? []);

            results.Add(new ASObject { ["id"] = obj.WorldFlatId });
        }

        world.CalculatePopulation();

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse().Data(results);
    }
}

public class BuyUpgradeBuildingsRequest
{
    [AmfParam(3)] public int[][] Params { get; set; } = [];
}

public class BuyUpgradeBuildingsRequestValidator : AbstractValidator<BuyUpgradeBuildingsRequest>
{
    public BuyUpgradeBuildingsRequestValidator()
    {
        RuleFor(x => x.Params).Must(p => p is { Length: > 0 } && p[0] is { Length: > 0 and <= 50 } ids && ids.Distinct().Count() == ids.Length);
    }
}
