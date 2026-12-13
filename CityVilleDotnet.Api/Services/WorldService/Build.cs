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

internal sealed class Build(CityVilleDbContext context) : AmfService<BuildRequest>
{
    public override async Task<ASObject> HandlePacket(BuildRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects.Where(o => (o.X == request.Building.Position.X && o.Y == request.Building.Position.Y) ||
                (!o.Deleted && o.StoredInId == null && o.EnergyModifier > 0)))
            .ThenInclude(x => x.FranchiseLocation)
            .Include(x => x.InventoryItems)
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (player is null) throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByCoord(request.Building.Position.X, request.Building.Position.Y, request.Building.Position.Z);
        if (obj is null) return new CityVilleResponse().Error(GameErrorType.ForceReload);

        if (obj.Builds is null)
            return new CityVilleResponse().Error(GameErrorType.ForceReload);

        if (obj.Deleted || obj.StoredInId is not null || obj.ClassName != BuildingClassType.ConstructionSite || obj.IsConstructionComplete())
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName);

        if (gameItem is null)
            throw new Exception($"Can't find game item for {obj.ItemName}");

        // Validate the saved construction and its final item before spending energy.
        if (gameItem.NumberOfStages is not > 0 || obj.RequiredStages != gameItem.NumberOfStages ||
            obj.Stage is null or < 0 || obj.Builds is null or < 0 ||
            obj.FinishedBuilds != obj.Builds || obj.Stage != obj.Builds ||
            string.IsNullOrEmpty(obj.TargetBuildingName) ||
            GameSettingsManager.Instance.GetItem(obj.TargetBuildingName) is null)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        int? energyCost = gameItem.EnergyCostPerBuild;
        if (gameItem.EnergyCost?.Build is { } raw)
        {
            if (!int.TryParse(raw, out var parsed))
                return new CityVilleResponse().Error(GameErrorType.InvalidData);
            energyCost = parsed;
        }
        if (energyCost is < 0)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);
        if (energyCost is > 0 and var cost)
            player.RemoveEnergy(cost);

        obj.AddConstructionStage();

        if (obj.Stage != gameItem.NumberOfStages)
            player.CollectDoobersRewards(obj.TargetBuildingName!, construction: true);

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse().Data(new ASObject
        {
            { "id", obj.WorldFlatId }
        });
    }
}

public class BuildRequest
{
    [AmfParam(1)] public BuildBuildingRequest Building { get; set; } = new();
}

public class BuildBuildingRequest
{
    [AmfParam("position")] public PerformActionPositionRequest Position { get; set; } = new();
}