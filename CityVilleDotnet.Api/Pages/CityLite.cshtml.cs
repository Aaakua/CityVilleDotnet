using CityVilleDotnet.Api.Common.Identity;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Pages;

// Read-only first step toward a native client. No gameplay mutations or arbitrary handler dispatch.
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CityLiteModel(CityVilleDbContext dbContext) : PageModel
{
    public List<CityMarker> Markers { get; private set; } = [];
    public int Gold { get; private set; }
    public int Cash { get; private set; }
    public int Energy { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var playerId = User.GetPlayerId();
        if (playerId is null) return RedirectToPage("/Account/Login");

        var player = await dbContext.Set<Player>().AsNoTracking()
            .Where(p => p.Id == playerId)
            .Select(p => new { p.Username, p.Level, p.ProfilePictureUrl, p.Gold, p.Cash, p.Energy })
            .FirstOrDefaultAsync(ct);
        if (player is null) return RedirectToPage("/Account/Login");
        ViewData["PlayerName"] = player.Username;
        ViewData["PlayerLevel"] = player.Level;
        ViewData["ProfilePictureUrl"] = player.ProfilePictureUrl ?? "/blank.png";
        Gold = player.Gold;
        Cash = player.Cash;
        Energy = player.Energy;

        var objects = await dbContext.Set<Player>().AsNoTracking()
            .Where(p => p.Id == playerId)
            .SelectMany(p => p.Worlds.Where(w => w.Type == WorldType.Main))
            .SelectMany(w => w.Objects.Where(o => !o.Deleted && o.StoredInId == null))
            .Select(o => new { o.WorldFlatId, o.X, o.Y, o.ItemName, o.TargetBuildingName, o.State })
            .ToListAsync(ct);
        foreach (var obj in objects)
        {
            var name = obj.TargetBuildingName ?? obj.ItemName;
            var settings = GameSettingsManager.Instance.GetItem(name);
            var icon = settings?.Images.FirstOrDefault(i => i.Name == "icon")?.Url;
            Markers.Add(new CityMarker(obj.WorldFlatId, obj.X, obj.Y, name, obj.State.ToString(), icon));
        }

        return Page();
    }

    public sealed record CityMarker(int Id, int X, int Y, string Name, string State, string? Icon);
}
