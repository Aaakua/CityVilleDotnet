using System.Xml.Linq;
using CityVilleDotnet.Api.Data;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration;

[Collection("Database")]
public class LabAuditTests(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Theory]
    [InlineData("assets/missions/wonder_crafting0_icon.png", true)]
    [InlineData("assets/missions/vesuvius3_icon.png", true)]
    [InlineData("assets/missions/vesuvius4_icon.png", false)]
    [InlineData("assets/missions/../wonder_crafting0_icon.png", false)]
    [InlineData("assets/winterTree/deco_winter_trees/deco_snow_tree_c_SE.png", true)]
    [InlineData("assets/winterTree/deco_winter_trees/deco_snow_tree_a_SE.png", false)]
    public void OnlyReviewedImagesAreAdmitted(string path, bool expected) =>
        Assert.Equal(expected, LocalArtwork.ReviewedPath(path));

    [Theory]
    [InlineData(true, false, 0)]
    [InlineData(true, true, 1)]
    [InlineData(false, false, 1)]
    public void CasinoKeepsOriginalAtlasesAndStaticSprite(bool hasBase, bool hasEffect, int remaining)
    {
        const string folder = "assets/businesses/bus_tall_casino/bus_tall_casino_";
        var doc = XDocument.Parse($"""
            <item><image name="static"><image url="{folder}SW.png"/>
            <image className="AnimatedBitmap"><asset url="{folder}light_anim_SW_5_248x358.png"/></image>
            </image><mechanic/></item>
            """);
        var files = new HashSet<string>();
        if (hasBase) files.Add(folder + "SW.png");
        if (hasEffect) files.Add(folder + "light_anim_SW_5_248x358.png");
        LocalArtwork.FilterMissingEffects(doc, files);
        Assert.Equal(remaining, doc.Descendants("asset").Count());
        Assert.Single(doc.Descendants("mechanic"));
        Assert.Single(doc.Descendants("image"), i => i.Attribute("url") != null);
    }

    [Fact]
    public void WorldObjectivesExcludeStoredAndDeletedItemsAndUnbuiltTargets()
    {
        var active = Faker.WorldObject(itemName: "test_kw_item", worldFlatId: 1);
        var stored = Faker.WorldObject(itemName: "test_kw_item", worldFlatId: 2);
        stored.StoreIn(10, 0);
        var removed = Faker.WorldObject(itemName: "test_kw_item", worldFlatId: 3, deleted: true);
        var site = Faker.WorldObject(itemName: "test_kw_item", worldFlatId: 4);
        site.SetAsConstructionSite("construction_3x3_2stage", 2);
        var world = Faker.World(objects: [active, stored, removed, site]);
        Assert.Equal(1, world.CountWorldObjectByKeyword("test_kw_a"));
        Assert.Equal(1, world.CountBuildingByNames(["test_kw_item", "test_kw_item"]));
        stored.TakeOutOfStorage(10, 10, 0);
        Assert.Equal(2, world.CountWorldObjectByKeyword("test_kw_a"));
    }

    [Theory]
    [InlineData("temp", true)]
    [InlineData("flat", true)]
    [InlineData("overlap", true)]
    [InlineData("collision", false)]
    [InlineData("duplicate", false)]
    [InlineData("misplaced", false)]
    [InlineData("unidentified", false)]
    public async Task FinishChecksBothPositionAndUniqueIdentity(string mode, bool allowed)
    {
        const int temp = 16777227;
        var site = Faker.WorldObject(itemName: "test_gated_building", className: BuildingClassType.Municipal,
            x: 10, y: 20, worldFlatId: 5, tempId: temp);
        site.SetAsConstructionSite("construction_3x3_2stage", 2);
        site.AddConstructionStage();
        site.AddConstructionStage();
        var other = Faker.WorldObject(itemName: "test_kw_other", x: mode is "overlap" or "unidentified" ? 10 : 40,
            y: 20, worldFlatId: mode == "collision" ? temp : 6, tempId: mode == "duplicate" ? temp : -1);
        var user = Faker.Player(world: Faker.World(objects: [other, site]));
        user.AddItem("test_gate_material", 2);
        var ct = TestContext.Current.CancellationToken;
        Context.Add(user);
        await Context.SaveChangesAsync(ct);
        Context.ChangeTracker.Clear();
        var request = new FinishRequest { Building = new BuildingFinishRequest
        {
            Id = mode switch { "flat" => 5, "unidentified" => 0, _ => temp },
            Position = new PerformActionPositionRequest { X = mode == "misplaced" ? 11 : 10, Y = 20 }
        }};
        var result = await new Finish(Context).HandlePacket(request, user.Id, ct);
        Assert.Equal((int)(allowed ? GameErrorType.NoError : GameErrorType.ForceReload), Convert.ToInt32(result["errorType"]));
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(p => p.InventoryItems).Include(p => p.Worlds).ThenInclude(w => w.Objects)
            .SingleAsync(p => p.Id == user.Id, ct);
        Assert.Equal(allowed ? 0 : 2, saved.CountInventoryItem("test_gate_material"));
        Assert.Equal(allowed ? "test_gated_building" : "construction_3x3_2stage", saved.GetWorld().GetBuildingById(5)!.ItemName);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public void RescueOnlyUsesVerifiedStaticArtWhenAllSourcesAreMissing(bool installed, bool recovered, bool expected)
    {
        const string folder = "assets/decorations/deco_alien_rescue_aliens/";
        const string name = "deco_alien_rescue_alien_dog_pre";
        const string sprite = folder + "local_" + name + "_SW.png";
        Assert.True(LocalArtwork.ReviewedPath(sprite));
        Assert.False(LocalArtwork.ReviewedPath(sprite.Replace("dog", "other")));
        var doc = XDocument.Parse($"""
            <items><item name="{name}"><image name="static" direction="SW" width="28">
              <image className="AnimatedBitmap"><asset url="{folder}atlas.png"/></image>
              <image url="{folder}shadow.png"/></image>
              <image name="icon" url="keep.png"/><mechanic/><cost>32000</cost></item></items>
            """);
        var index = new Dictionary<string, string>();
        if (installed) index.Add("/" + sprite, "local.png");
        LocalArtwork.RepairRescueArt(doc, recovered ? [folder + "atlas.png"] : [], index);
        var group = doc.Descendants("image").First();
        Assert.Equal(expected, (string?)group.Element("image")?.Attribute("url") == sprite);
        Assert.Equal(!expected, group.Descendants("asset").Any());
        Assert.Equal("28", (string?)group.Attribute("width"));
        Assert.Equal("32000", doc.Descendants("cost").Single().Value);
        Assert.Single(doc.Descendants("mechanic"));
        Assert.Contains(doc.Descendants("image"), e => (string?)e.Attribute("url") == "keep.png");
    }
}
