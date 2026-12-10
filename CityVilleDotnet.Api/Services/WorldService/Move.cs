using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

public class Move(CityVilleDbContext context) : AmfService<MoveRequest>
{
    public override async Task<ASObject> HandlePacket(MoveRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var user = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            // Quest progress also recalculates world and inventory snapshots.
            // Loading only the moved object would erase counts of unrelated objects.
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.CrewMembers)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.StorageItems)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.Slots)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.MapRects)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.IncentivizedExpansions)
            .Include(x => x.InventoryItems)
            .Include(x => x.Collections).ThenInclude(x => x.Items)
            .Include(x => x.Masteries)
            .Include(x => x.Coupons)
            .Include(x => x.Cars)
            .Include(x => x.CraftingParts)
            .Include(x => x.Franchises).ThenInclude(x => x.Locations)
            .Include(x => x.Quests)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (user is null) throw new Exception("Player not found");

        var obj = user.GetWorld().GetBuildingByClientId(request.Building.Id);

        obj.MoveTo(request.Building.Position.X, request.Building.Position.Y, request.Building.Position.Z, request.Building.Direction);

        user.HandleQuestsProgress("moveByName", itemName: obj.ItemName);

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class MoveRequest
{
    [AmfParam(1)] public MoveBuildingRequest Building { get; set; } = new();
}

public class MoveBuildingRequest
{
    [AmfParam("position")] public PerformActionPositionRequest Position { get; set; } = new();
    [AmfParam("direction")] public int Direction { get; set; }
    [AmfParam("id")] public int Id { get; set; }
}