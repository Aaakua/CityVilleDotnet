using System.Data;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Pages;

[Authorize]
public class CheatToolsModel(UserManager<ApplicationUser> userManager, CityVilleDbContext dbContext,
    IConfiguration configuration, ILogger<CheatToolsModel> logger) : PageModel
{
    public IActionResult OnGet() => NotFound();

    public IActionResult OnGetItems(string? q, int offset = 0)
    {
        if (!configuration.GetValue<bool>("enableCheat")) return StatusCode(403);
        q = (q ?? "").Trim();
        if (q.Length > 100 || offset < 0 || offset > 100000) return BadRequest();
        var items = GameSettingsManager.Instance.GetItems()
            .Where(x => x.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                        x.Type?.Contains(q, StringComparison.OrdinalIgnoreCase) == true)
            .OrderBy(x => x.Name, StringComparer.Ordinal).ToList();
        return new JsonResult(new
        {
            total = items.Count,
            items = items.Skip(offset).Take(24).Select(x => new
            {
                name = x.Name, type = x.Type, coins = x.Cost, cash = x.Cash,
                level = x.RequiredLevel, icon = x.Images?.FirstOrDefault(i => i.Name == "icon")?.Url
            })
        });
    }

    public async Task<IActionResult> OnGetQuestsAsync(CancellationToken ct)
    {
        if (!configuration.GetValue<bool>("enableCheat")) return StatusCode(403);
        var currentUser = await userManager.GetUserAsync(User);
        if (currentUser is null) return Unauthorized();
        var player = await dbContext.Set<Player>().AsNoTracking().Include(x => x.Quests)
            .FirstOrDefaultAsync(x => x.AppUser!.Id == currentUser.Id, ct);
        if (player is null) return NotFound();
        return new JsonResult(player.Quests.OrderBy(x => x.QuestType).ThenBy(x => x.Name).Select(x =>
        {
            var settings = QuestSettingsManager.Instance.GetItem(x.Name);
            return new
            {
                name = x.Name, status = x.QuestType.ToString(),
                tasks = settings?.Tasks.Tasks.Select((t, i) => new
                {
                    action = t.Action, type = t.Type, total = t.Total,
                    progress = (long)x.Progress.ElementAtOrDefault(i) + x.Purchased.ElementAtOrDefault(i)
                }).ToList()
            };
        }));
    }

    public async Task<IActionResult> OnPostCompleteAsync(string name, CancellationToken ct)
    {
        if (!configuration.GetValue<bool>("enableCheat")) return StatusCode(403);
        if (string.IsNullOrWhiteSpace(name) || name.Length > 128) return BadRequest();
        var currentUser = await userManager.GetUserAsync(User);
        if (currentUser is null) return Unauthorized();
        var settings = QuestSettingsManager.Instance.GetItem(name);
        if (settings?.Tasks?.Tasks is not { Count: > 0 } tasks ||
            tasks.Any(t => !int.TryParse(t.Total, out var total) || total < 0))
            return new JsonResult(new { error = "InvalidMission" }) { StatusCode = 400 };

        await using var tx = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            // Same player graph used by the native PingFeedQuests service.
            var player = await dbContext.Set<Player>().AsSplitQuery()
                .Include(x => x.Quests)
                .Include(x => x.Collections).ThenInclude(x => x.Items)
                .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
                    .ThenInclude(x => x.Objects).ThenInclude(x => x.CrewMembers)
                .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
                    .ThenInclude(x => x.Objects).ThenInclude(x => x.Slots)
                .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType)).ThenInclude(x => x.MapRects)
                .Include(x => x.Masteries).Include(x => x.InventoryItems).Include(x => x.Cars)
                .Include(x => x.CraftingParts).Include(x => x.Franchises).ThenInclude(x => x.Locations)
                .Include(x => x.SeenFlags).Include(x => x.Coupons)
                .FirstOrDefaultAsync(x => x.AppUser!.Id == currentUser.Id, ct);
            if (player is null) return NotFound();
            var matches = player.Quests.Where(x => x.Name == name).ToList();
            if (matches.Count != 1 || matches[0].QuestType != QuestType.Active)
                return new JsonResult(new { error = "Conflict" }) { StatusCode = 409 };
            var quest = matches[0];
            quest.Progress = tasks.Select(t => int.Parse(t.Total)).ToArray();
            quest.Purchased = new int[tasks.Count];
            dbContext.Set<InventoryItem>().RemoveRange(player.CheckCompletedQuests(name));
            await dbContext.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new JsonResult(new { ok = true, message = "Done" });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Cheat quest completion failed for {QuestName}", name);
            return new JsonResult(new { error = "Failed" }) { StatusCode = 409 };
        }
    }
}
