using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration;

[Collection("Database")]
public class DistrictGrantTests(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Theory]
    [InlineData(19, false, null, false)]
    [InlineData(20, false, null, true)]
    [InlineData(20, true, null, false)]
    [InlineData(20, true, 0, false)]
    [InlineData(20, true, 1, true)]
    [InlineData(19, true, 1, false)]
    public void GrantRequiresOriginalConditions(int level, bool theater, int? variant, bool expected)
    {
        var group = new ValidateGroup();
        group.Functions.Add(new() { Class = "ScriptingConditionsUtil", Name = "playerRequiredLevel", Level = 20 });
        if (theater) group.Functions.Add(new() { Class = "ExperimentValidationUtil", Name = "isVariantGreaterThan",
            Experiment = DistrictGrants.Broadway, VariantText = "0" });
        var rule = new ValidateItem { Name = "fixture", AllOf = [group] };
        Assert.Equal(expected, DistrictGrants.Allowed(rule, level, theater, variant));
        group.Functions.Add(new() { Name = "unknown" });
        Assert.False(DistrictGrants.Allowed(rule, level, theater, variant));
    }

    [Theory]
    [InlineData("mall_solar", "mall_solar_level3")]
    [InlineData("macro_broadway", "construction_broadway_fantasm")]
    [InlineData("macro_keys_land_hillside", "deco_keys_hillside_bg")]
    public async Task GrantPersistsOnceAndRespectsTransformedObjects(string item, string child)
    {
        var player = Faker.Player();
        string[] family = [item, child];
        Assert.False(DistrictGrants.Recover(player, [child], "alreadyOwned", item, family));
        Assert.Equal(0, player.CountInventoryItem(item));
        Assert.True(DistrictGrants.Recover(player, [], "firstGrant", item, family));
        Context.Add(player);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<CityVilleDotnet.Domain.Entities.Player>()
            .Include(p => p.InventoryItems).Include(p => p.SeenFlags)
            .SingleAsync(p => p.Id == player.Id, TestContext.Current.CancellationToken);
        Assert.Equal(1, saved.CountInventoryItem(item));
        Assert.False(DistrictGrants.Recover(saved, [], "firstGrant", item, family));
        Assert.Equal(1, saved.CountInventoryItem(item));
    }
}
