using CityVilleDotnet.Common.Utils;

namespace CityVilleDotnet.Domain.Entities;

public static class DailyRewardState
{
    public const string ClaimFlag = "cvserver_daily_drip_day";

    public static int UtcDay()
    {
        var now = ServerUtils.TimeProvider.GetUtcNow();
        return now.Year * 10000 + now.Month * 100 + now.Day;
    }

    public static bool ClaimedToday(Player player) =>
        player.Flags.Any(f => f.Name == ClaimFlag && f.Value >= UtcDay());
}
