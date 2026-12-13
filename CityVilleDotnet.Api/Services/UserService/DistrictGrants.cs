using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Api.Services.UserService;

internal static class DistrictGrants
{
    internal const string Broadway = "cv_broadway_theater_1";

    internal static bool Allowed(ValidateItem? rule, int level, bool theater, int? variant)
    {
        if (level < 20 || rule == null || rule.AnyOf.Count != 0 || rule.AllOf.Count != 1) return false;
        var group = rule.AllOf[0];
        if (group.AnyOf.Count != 0 || group.AllOf.Count != 0 || group.Functions.Count != (theater ? 2 : 1)) return false;
        if (group.Functions.Count(f => f is { Class: "ScriptingConditionsUtil", Name: "playerRequiredLevel", Level: 20 }) != 1)
            return false;
        return !theater || (variant > 0 && group.Functions.Any(f => f is
            { Class: "ExperimentValidationUtil", Name: "isVariantGreaterThan", Experiment: Broadway, Variant: 0 }));
    }

    // The inventory, archived objects, construction targets and macro parents all count as prior ownership.
    internal static bool Recover(Player player, HashSet<string> owned, string key, string item, string[] family)
    {
        if (player.HasSeenFlag(key)) return false;
        var present = family.Any(owned.Contains) || player.InventoryItems.Any(i => family.Contains(i.Name));
        if (!present) player.AddItem(item);
        if (present || player.InventoryItems.Any(i => i.Name == item && i.Amount > 0))
            player.SetSeenFlag(key);
        return !present && player.HasSeenFlag(key);
    }

    internal static void Apply(Player player, HashSet<string> owned, int? variant)
    {
        var settings = GameSettingsManager.Instance;
        bool Active(string name) => player.Quests.Any(q => q.Name == name && q.QuestType == QuestType.Active);
        foreach (var grant in settings.DistrictItems)
        {
            var theater = grant.Key == "grantBroadway";
            if (!Active(theater ? "qf_broadway_fantasm" : "q_mall_solar") ||
                settings.GetItem(grant.Names) == null ||
                !Allowed(settings.GetValidator(grant.Validator), player.Level, theater, variant)) continue;
            Recover(player, owned, grant.Key, grant.Names, theater
                ? ["macro_broadway", "construction_broadway_dogs", "construction_broadway_tigerprince",
                   "construction_broadway_fantasm", "broadway_dogs", "broadway_tigerprince", "broadway_fantasm"]
                : ["mall_solar", "mall_solar_level2", "mall_solar_level3"]);
        }
        const string hill = "macro_keys_land_hillside";
        if (player.Level >= 30 && Active("q_keys_hillside") && settings.GetItem(hill) != null &&
            QuestSettingsManager.Instance.GetItem("q_keys_hillside")?.Init?.Functions?.Any(f =>
                f.Name == "grantItemOnInit" && f.ItemName == hill) == true)
            Recover(player, owned, "grantHillside2012", hill,
                [hill, "deco_keys_hillside_bg", "deco_key_hillside_anim", "res_key_hillside_house",
                 "res_key_hillside_house_two", "res_key_hillside_house_three", "res_key_hillside_house_four",
                 "res_key_hillside_house_five"]);
    }
}
