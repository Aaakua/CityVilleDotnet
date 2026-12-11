using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.InventoryItem;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public sealed class PlaceFromStorageRegressionTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const string Key = "test_storage";
    private static PlaceFromStorageRequest Request(string name, int x = 10) => new()
    {
        Building = new BuildingPlaceFromStorageRequest
        {
            ItemName = name, Direction = 1,
            Position = new PerformActionPositionRequest { X = x, Y = 20, Z = 0 }
        },
        Storage = [new StorageDetails { Key = Key }]
    };

    [Theory]
    [InlineData("deco_tree", BuildingClassType.Decoration)]
    [InlineData("road", BuildingClassType.Road)]
    public async Task StaticStack_RoundTripRestoresOneObjectWithoutCharging(string name, BuildingClassType cls)
    {
        var ct = TestContext.Current.CancellationToken;
        var original = Faker.WorldObject(itemName: name, className: cls, x: 3, y: 4);
        var user = Faker.Player(world: Faker.World(objects: [original]));
        var gold = user.Gold;
        await Context.AddAsync(user, ct);
        await Context.SaveChangesAsync(ct);
        Context.ChangeTracker.Clear();

        var store = new SendToStorageRequest
        {
            Building = new BuildingSendToStorageRequest
            {
                Position = new PerformActionPositionRequest { X = 3, Y = 4, Z = 0 }
            },
            Storage = [new StorageDetails { Key = Key }]
        };
        var sent = await new SendToStorage(Context).HandlePacket(store, user.Id, ct);
        sent["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();

        var response = await new PlaceFromStorage(Context).HandlePacket(Request(name), user.Id, ct);
        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();

        var saved = await Context.Set<Player>().Include(p => p.InventoryItems)
            .Include(p => p.Worlds).ThenInclude(w => w.Objects).SingleAsync(p => p.Id == user.Id, ct);
        saved.Gold.Should().Be(gold);
        saved.InventoryItems.Should().NotContain(i => i.Name == name && i.StorageType == Key);
        var placed = saved.Worlds.SelectMany(w => w.Objects).Should().ContainSingle(o => o.ItemName == name).Which;
        placed.X.Should().Be(10);
        placed.Y.Should().Be(20);
        placed.Direction.Should().Be(1);
        placed.ClassName.Should().Be(cls);
        placed.State.Should().Be(WorldObjectState.Static);
    }

    [Fact]
    public async Task StaticStack_MultipleUnitsRemainSeparate()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = Faker.Player(world: Faker.World());
        user.InventoryItems.Add(Faker.InventoryItem(itemName: "deco_tree", amount: 2, storageType: Key));
        await Context.AddAsync(user, ct);
        await Context.SaveChangesAsync(ct);
        Context.ChangeTracker.Clear();

        var handler = new PlaceFromStorage(Context);
        (await handler.HandlePacket(Request("deco_tree"), user.Id, ct))["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(p => p.InventoryItems).SingleAsync(p => p.Id == user.Id, ct);
        saved.InventoryItems.Should().ContainSingle(i => i.Name == "deco_tree" && i.StorageType == Key).Which.Amount.Should().Be(1);
        Context.ChangeTracker.Clear();
        (await handler.HandlePacket(Request("deco_tree", 11), user.Id, ct))["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
        var final = await Context.Set<Player>().Include(p => p.InventoryItems)
            .Include(p => p.Worlds).ThenInclude(w => w.Objects).SingleAsync(p => p.Id == user.Id, ct);
        final.InventoryItems.Should().NotContain(i => i.Name == "deco_tree" && i.StorageType == Key);
        final.Worlds.SelectMany(w => w.Objects).Where(o => o.ItemName == "deco_tree").Select(o => o.X)
            .Should().BeEquivalentTo(new[] { 10, 11 });
    }

    [Theory]
    [InlineData("unknown_storage_fixture")]
    [InlineData("bus_bakery")]
    public async Task UnsupportedSnapshotlessStack_IsNotConsumed(string name)
    {
        var ct = TestContext.Current.CancellationToken;
        var user = Faker.Player(world: Faker.World());
        user.InventoryItems.Add(Faker.InventoryItem(itemName: name, amount: 2, storageType: Key));
        await Context.AddAsync(user, ct);
        await Context.SaveChangesAsync(ct);
        Context.ChangeTracker.Clear();

        var response = await new PlaceFromStorage(Context).HandlePacket(Request(name), user.Id, ct);
        response["errorType"].Should().Be((int)GameErrorType.InvalidState);
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(p => p.InventoryItems)
            .Include(p => p.Worlds).ThenInclude(w => w.Objects).SingleAsync(p => p.Id == user.Id, ct);
        saved.InventoryItems.Should().ContainSingle(i => i.Name == name && i.StorageType == Key).Which.Amount.Should().Be(2);
        saved.Worlds.SelectMany(w => w.Objects).Should().NotContain(o => o.ItemName == name);
    }
}
