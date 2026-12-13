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

        if (request.Params.Operation is not ("performExplode" or "placeCandidate" or "moveCandidate"))
            return new CityVilleResponse().Error(GameErrorType.InvalidData);

        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.MacroObjects)
            .Include(x => x.InventoryItems)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var world = player.GetWorld();

        var owner = world.GetBuildingByClientId(request.ObjectId);

        if (owner.Deleted || owner.StoredInId is not null) return new CityVilleResponse().Error(GameErrorType.InvalidState);
        var gameItem = GameSettingsManager.Instance.GetItem(owner.ItemName) ?? throw new Exception($"Can't find game item for {owner.ItemName}");

        var mechanic = gameItem.Mechanics?.GetMechanicByGameMode(request.GameMode)?.GetMechanicItemByType("macroObject")
                       ?? throw new Exception($"No macroObject mechanic found for {owner.ItemName} in game mode {request.GameMode}");

        if (request.Params.Operation == "placeCandidate")
        {
            world.PlaceMacroObjectCandidate(owner, mechanic.PlacementValidator ?? throw new Exception($"No placementValidator defined on macroObject mechanic for {owner.ItemName}"));
        }
        else if (request.Params.Operation == "moveCandidate")
        {
            owner.DetachFromMacroObject();
        }
        else
        {
            if (mechanic.ExplodeToRect is null || mechanic.MacroPrefix is null)
                throw new Exception($"No explodeToRect or macroPrefix defined on macroObject mechanic for {owner.ItemName}");

            var worldRect = GameSettingsManager.Instance.GetWorldRect(mechanic.ExplodeToRect)
                            ?? throw new Exception($"Can't find world rect {mechanic.ExplodeToRect}");

            // Preflight the rectangle and client IDs before touching inventory.
            if (request.Params.TempIds is null ||
                !worldRect.Objects.Objects.Any() ||
                worldRect.Objects.Objects.Any(o => GameSettingsManager.Instance.GetItem(o.ItemName) is null ||
                    (long)owner.X + o.X is < int.MinValue or > int.MaxValue ||
                    (long)owner.Y + o.Y is < int.MinValue or > int.MaxValue) ||
                world.Objects.Any(o => o.StoredInId == owner.WorldFlatId) ||
                world.GetMacroObjectByName($"{mechanic.MacroPrefix}_{world.MacroObjectIdCounter}") is not null)
                return new CityVilleResponse().Error(GameErrorType.InvalidData);

            var tempIds = new Dictionary<string,int>(StringComparer.Ordinal);
            foreach (var pair in request.Params.TempIds)
            {
                if (pair.Value is null || pair.Value is bool ||
                    !int.TryParse(Convert.ToString(pair.Value,System.Globalization.CultureInfo.InvariantCulture),
                        System.Globalization.NumberStyles.Integer,System.Globalization.CultureInfo.InvariantCulture,out var id))
                    return new CityVilleResponse().Error(GameErrorType.InvalidData);
                tempIds.Add(pair.Key,id);
            }

            if (mechanic.GateName is not null)
            {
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
