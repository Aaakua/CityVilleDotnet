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
        if (request.Params.Length == 0 || request.Params[0].Length == 0 || request.Params[0].Distinct().Count() != request.Params[0].Length)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);
        var buildings = request.Params[0].Select(world.GetBuildingByClientId).ToList();
        if (buildings.Select(obj => obj.Id).Distinct().Count() != buildings.Count)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        var cashCost = GameSettingsManager.Instance.GetItem(buildings[0].ItemName)?.Upgrade?.CashCost;

        if (cashCost is null)
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        if (buildings.Any(obj => GameSettingsManager.Instance.GetItem(obj.ItemName)?.Upgrade is not { IsRandom: false } upgrade ||
            string.IsNullOrEmpty(upgrade.Name) || GameSettingsManager.Instance.GetItem(upgrade.Name) is null))
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        player.RemoveCash(Convert.ToInt32(cashCost));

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
        RuleFor(x => x.Params).NotEmpty();
        RuleFor(x => x.Params[0]).NotEmpty().Must(ids => ids.Length <= 50).When(x => x.Params.Length > 0);
    }
}
