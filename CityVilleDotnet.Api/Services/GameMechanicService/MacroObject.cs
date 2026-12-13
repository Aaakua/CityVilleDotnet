using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

public class MacroObject(CityVilleDbContext context) : AmfService<MacroObjectRequest>
{
    public override async Task<ASObject> HandlePacket(MacroObjectRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        if (request.Params is null) return new CityVilleResponse().Error(GameErrorType.InvalidData);
        if (request.Params.Operation == "sellCandidate")
            return GatewayService.CreateEmptyResponse();

        if (request.ObjectId == -1 || string.IsNullOrWhiteSpace(request.GameMode) || request.Params.Operation is not ("performExplode" or "placeCandidate" or "moveCandidate"))
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.MacroObjects)
            .Include(x => x.InventoryItems)
            .Include(x => x.Quests)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var world = player.GetWorld();

        if (world.Objects.Count(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId) > 1)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);
        var owner = world.GetBuildingByClientId(request.ObjectId);

        if (owner.Deleted || owner.StoredInId is not null) return new CityVilleResponse().Error(GameErrorType.InvalidState);
        var gameItem = GameSettingsManager.Instance.GetItem(owner.ItemName);
        var mechanic = gameItem?.Mechanics?.GetMechanicByGameMode(request.GameMode)?.GetMechanicItemByType("macroObject");
        if (gameItem is null || mechanic is null)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        if (request.Params.Operation == "placeCandidate")
        {
            if (string.IsNullOrWhiteSpace(mechanic.PlacementValidator))
                return new CityVilleResponse().Error(GameErrorType.InvalidData);
            world.PlaceMacroObjectCandidate(owner, mechanic.PlacementValidator);
        }
        else if (request.Params.Operation == "moveCandidate")
        {
            owner.DetachFromMacroObject();
        }
        else
        {
            if (string.IsNullOrWhiteSpace(mechanic.ExplodeToRect) || string.IsNullOrWhiteSpace(mechanic.MacroPrefix))
                return new CityVilleResponse().Error(GameErrorType.InvalidData);

            var worldRect = GameSettingsManager.Instance.GetWorldRect(mechanic.ExplodeToRect);
            if (worldRect is null)
                return new CityVilleResponse().Error(GameErrorType.InvalidData);

            if (!ExplodePreflight.TryPrepare(world,owner,worldRect,request.Params.TempIds,out var tempIds) ||
                world.MacroObjectIdCounter is < 0 or int.MaxValue ||
                world.GetMacroObjectByName($"{mechanic.MacroPrefix}_{world.MacroObjectIdCounter}") is not null)
                return new CityVilleResponse().Error(GameErrorType.InvalidData);

            if (mechanic.GateName is not null)
            {
                if (!gameItem.HasValidUpgradeGateGraph(mechanic.GateName))
                    return new CityVilleResponse().Error(GameErrorType.InvalidData);
                if (!player.CanConsumeInventoryGate(gameItem, mechanic.GateName))
                    return new CityVilleResponse().Error(GameErrorType.InvalidState);
                foreach (var consumed in player.ConsumeInventoryGate(gameItem, mechanic.GateName))
                {
                    context.Set<InventoryItem>().Remove(consumed);
                }
            }

            var children = world.Explode(owner, worldRect, tempIds);
            world.CreateMacroObject(mechanic.MacroPrefix, owner.ItemName, children);
            context.Remove(owner);

            world.CalculatePopulation();
        }

        player.RefreshGlassFactoryObjectives();
        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse().MetaData(new ASObject { ["QuestComponent"] = AmfConverter.Convert(player.Quests.ToQuestComponent()) });
    }
}

public class MacroObjectRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(2)] public string GameMode { get; set; } = string.Empty;
    [AmfParam(3)] public MacroObjectParamsRequest Params { get; set; } = new();
}

public class MacroObjectParamsRequest
{
    [AmfParam("operation")] public string Operation { get; set; } = string.Empty;
    [AmfParam("tempIds")] public ASObject? TempIds { get; set; }
}
