using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.UserService;

internal sealed class ProcessVisitsBatch(CityVilleDbContext context, ILogger<ProcessVisitsBatch> logger) : AmfService<ProcessVisitsBatchRequest>
{
    public override async Task<ASObject> HandlePacket(ProcessVisitsBatchRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var visits = CollectVisits(request.Content);
        var ids = visits.Keys.ToArray();

        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects.Where(w => ids.Contains(w.WorldFlatId) || ids.Contains(w.TempId)))
            .ThenInclude(x => x.SupplyResources)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var world = player.GetWorld();

        foreach (var obj in world.Objects)
        {
            if (!TryFindVisits(visits, obj.WorldFlatId, obj.TempId, out var id, out var count)) continue;

            if (!obj.UpdateVisits(count))
            {
                logger.LogWarning("Visits refused for player {PlayerId} on building {ObjectId} (flat id {FlatId}) {ItemName} {ClassName} {State}", playerId, obj.Id, id, obj.ItemName, obj.ClassName, obj.State);
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
    // Preserve the original protocol: aggregate actions per object before touching
    // the database. Invalid negative or overflowing counts must not mutate saves.
    internal static Dictionary<int, int> CollectVisits(ASObject content)
    {
        var visits = new Dictionary<int, int>();
        foreach (var (key, value) in content)
        {
            if (!int.TryParse(key, out var id) || value is not ASObject actions)
                continue;
            foreach (var (_, actionInfo) in actions)
            {
                if (actionInfo is not ASObject dict || !dict.TryGetValue("count", out var flatCount))
                    continue;
                var count = Convert.ToInt32(flatCount);
                if (count < 0) throw new ArgumentOutOfRangeException(nameof(content), "Negative visit count");
                visits.TryGetValue(id, out var previous);
                visits[id] = checked(previous + count);
            }
        }
        return visits;
    }

    internal static bool TryFindVisits(IReadOnlyDictionary<int, int> visits, int flatId, int tempId,
        out int id, out int count)
    {
        // Preserve flat-id priority and the existing -1 sentinel behavior.
        if (visits.TryGetValue(flatId, out count)) { id = flatId; return id != -1; }
        if (visits.TryGetValue(tempId, out count)) { id = tempId; return id != -1; }
        id = -1; count = 0; return false;
    }

}

public class ProcessVisitsBatchRequest
{
    [AmfParam(0)] public ASObject Content { get; set; } = [];
}