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
using CityVilleDotnet.Domain.GameEntities;
using FluorineFx;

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

    [Fact]
    public async Task StatefulSnapshot_RestoresSameDatabaseObjectAndOriginalState()
    {
        var ct = TestContext.Current.CancellationToken;
        var original = Faker.WorldObject(itemName: "bus_bakery", className: BuildingClassType.Business,
            state: WorldObjectState.ClosedHarvestable, x: 3, y: 4, buildTime: 100, plantTime: 200);
        original.Rename("Panaderia");
        original.IncrementMechanicCounter("test_storage_counter");
        original.HarvestEndTimer(180, true);
        var end = original.HarvestEndTime;
        var user = Faker.Player(world: Faker.World(objects: [original]));
        await Context.AddAsync(user, ct);
        await Context.SaveChangesAsync(ct);
        var id = original.Id;
        Context.ChangeTracker.Clear();

        var store = new SendToStorageRequest
        {
            Building = new BuildingSendToStorageRequest
            {
                Position = new PerformActionPositionRequest { X = 3, Y = 4, Z = 0 }
            },
            Storage = [new StorageDetails { Key = Key }]
        };
        (await new SendToStorage(Context).HandlePacket(store, user.Id, ct))["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
        (await new PlaceFromStorage(Context).HandlePacket(Request("bus_bakery"), user.Id, ct))["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();

        var saved = await Context.Set<Player>().Include(p => p.InventoryItems)
            .Include(p => p.Worlds).ThenInclude(w => w.Objects).ThenInclude(o => o.MechanicCounters)
            .SingleAsync(p => p.Id == user.Id, ct);
        var obj = saved.Worlds.SelectMany(w => w.Objects).Should().ContainSingle(o => o.ItemName == "bus_bakery").Which;
        obj.Id.Should().Be(id);
        obj.CustomName.Should().Be("Panaderia");
        obj.State.Should().Be(WorldObjectState.ClosedHarvestable);
        obj.BuildTime.Should().Be(100);
        obj.PlantTime.Should().Be(200);
        obj.HarvestEndTime.Should().BeCloseTo(end!.Value, TimeSpan.FromMilliseconds(2));
        obj.UpgradeActionCount.Should().Be(1);
        obj.MechanicCounters.Should().ContainSingle(c => c.MechanicType == "test_storage_counter").Which.Count.Should().Be(1);
        obj.X.Should().Be(10);
        obj.Direction.Should().Be(1);
        saved.InventoryItems.Should().NotContain(i => i.Name == "bus_bakery" && i.StorageType == Key);
    }

    [Fact]
    public async Task TwoStatefulObjects_UseDistinctRowsAndSelectOriginalClientIndex()
    {
        var ct = TestContext.Current.CancellationToken;
        var first = Faker.WorldObject(itemName: "bus_bakery", className: BuildingClassType.Business, x: 3, y: 4, worldFlatId: 1);
        first.Rename("Primera");
        var second = Faker.WorldObject(itemName: "bus_bakery", className: BuildingClassType.Business, x: 5, y: 6, worldFlatId: 2);
        second.Rename("Segunda");
        var warehouse = Faker.WorldObject(itemName: "test_inventory_warehouse", className: BuildingClassType.ItemStorage, x: 8, y: 8, worldFlatId: 3);
        var user = Faker.Player(world: Faker.World(objects: [first, second, warehouse]));
        await Context.AddAsync(user, ct);
        await Context.SaveChangesAsync(ct);
        var firstId = first.Id;
        var secondId = second.Id;
        Context.ChangeTracker.Clear();

        SendToStorageRequest Store(int x, int y) => new()
        {
            Building = new BuildingSendToStorageRequest { Position = new PerformActionPositionRequest { X = x, Y = y, Z = 0 } },
            Storage = [new StorageDetails { Key = Key }]
        };
        (await new SendToStorage(Context).HandlePacket(Store(3, 4), user.Id, ct))["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
        (await new SendToStorage(Context).HandlePacket(Store(5, 6), user.Id, ct))["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();

        var saved = await Context.Set<Player>().Include(p => p.InventoryItems).ThenInclude(i => i.StoredObject)
            .Include(p => p.Worlds).ThenInclude(w => w.Objects).SingleAsync(p => p.Id == user.Id, ct);
        var rows = saved.InventoryItems.Where(i => i.Name == "bus_bakery" && i.StorageType == Key).OrderBy(i => i.Id).ToArray();
        rows.Select(i => i.StoredObject!.Id).Should().Equal(firstId, secondId);
        rows.Select(i => i.Amount).Should().Equal(1, 1);
        var types = (Dictionary<string, object>)saved.ToStorageComponentDto()["m_storage"];
        var bins = (Dictionary<string, object>)types["itemType"];
        var bin = (Dictionary<string, object>)bins[Key];
        var inventory = (Dictionary<string, object>)bin["m_storage"];
        var vector = (List<WorldObjectDto>)inventory["bus_bakery"];
        vector.Select(o => o.WorldFlatId).Should().Equal(1, 2);
        Context.ChangeTracker.Clear();

        // Same argument layout as TMoveFromStorage.signedWorldAction: action,
        // saved building, enqueue time and transaction parameters.
        object[] packet = ["placeFromStorage", new ASObject
        {
            ["itemName"] = "bus_bakery", ["direction"] = 1,
            ["position"] = new ASObject { ["x"] = 10, ["y"] = 20, ["z"] = 0 }
        }, 0, new object[] { new ASObject { ["storageKey"] = Key, ["itemIndex"] = 1 } }];
        (await new PlaceFromStorage(Context).HandlePacket(packet, user.Id, ct))["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
        var final = await Context.Set<Player>().Include(p => p.InventoryItems).ThenInclude(i => i.StoredObject)
            .Include(p => p.Worlds).ThenInclude(w => w.Objects).SingleAsync(p => p.Id == user.Id, ct);
        final.InventoryItems.Should().ContainSingle(i => i.Name == "bus_bakery" && i.StorageType == Key)
            .Which.StoredObject!.Id.Should().Be(firstId);
        final.Worlds.SelectMany(w => w.Objects).Should().ContainSingle(o => o.Id == secondId)
            .Which.CustomName.Should().Be("Segunda");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(2)]
    public async Task AmbiguousOrOutOfRangeSelection_LeavesBothRowsUntouched(int? index)
    {
        var ct = TestContext.Current.CancellationToken;
        var user = Faker.Player(world: Faker.World());
        user.InventoryItems.Add(new InventoryItem("bus_bakery", 1, Key,
            Faker.WorldObject(itemName: "bus_bakery", className: BuildingClassType.Business)));
        user.InventoryItems.Add(new InventoryItem("bus_bakery", 1, Key,
            Faker.WorldObject(itemName: "bus_bakery", className: BuildingClassType.Business)));
        await Context.AddAsync(user, ct);
        await Context.SaveChangesAsync(ct);
        Context.ChangeTracker.Clear();
        var request = Request("bus_bakery");
        request.Storage[0].ItemIndex = index;
        (await new PlaceFromStorage(Context).HandlePacket(request, user.Id, ct))["errorType"].Should().Be((int)GameErrorType.InvalidState);
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(p => p.InventoryItems).ThenInclude(i => i.StoredObject)
            .Include(p => p.Worlds).ThenInclude(w => w.Objects).SingleAsync(p => p.Id == user.Id, ct);
        saved.InventoryItems.Where(i => i.Name == "bus_bakery" && i.StorageType == Key).Should().HaveCount(2);
        saved.Worlds.SelectMany(w => w.Objects).Should().NotContain(o => o.ItemName == "bus_bakery");
    }

    [Fact]
    public async Task GroupedLegacySnapshot_IsNotDuplicatedOrConsumed()
    {
        var ct = TestContext.Current.CancellationToken;
        var snapshot = Faker.WorldObject(itemName: "bus_bakery", className: BuildingClassType.Business);
        var user = Faker.Player(world: Faker.World());
        user.InventoryItems.Add(new InventoryItem("bus_bakery", 2, Key, snapshot));
        await Context.AddAsync(user, ct);
        await Context.SaveChangesAsync(ct);
        Context.ChangeTracker.Clear();
        (await new PlaceFromStorage(Context).HandlePacket(Request("bus_bakery"), user.Id, ct))["errorType"].Should().Be((int)GameErrorType.InvalidState);
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(p => p.InventoryItems).ThenInclude(i => i.StoredObject)
            .Include(p => p.Worlds).ThenInclude(w => w.Objects).SingleAsync(p => p.Id == user.Id, ct);
        var item = saved.InventoryItems.Should().ContainSingle(i => i.Name == "bus_bakery" && i.StorageType == Key).Which;
        item.Amount.Should().Be(2);
        item.StoredObject.Should().NotBeNull();
        saved.Worlds.SelectMany(w => w.Objects).Should().NotContain(o => o.ItemName == "bus_bakery");
    }

    [Theory]
    [InlineData("test_greenhouse", BuildingClassType.GreenHouse, false)]
    [InlineData("test_cruise_ship", BuildingClassType.HarvestableShip, false)]
    [InlineData("deco_tree", BuildingClassType.Decoration, true)]
    public async Task UnsupportedOrStatefulStackable_IsNotDestroyedOnSend(string name, BuildingClassType cls, bool named)
    {
        var ct = TestContext.Current.CancellationToken;
        var original = Faker.WorldObject(itemName: name, className: cls, x: 3, y: 4);
        if (named) original.Rename("Original");
        var user = Faker.Player(world: Faker.World(objects: [original]));
        await Context.AddAsync(user, ct);
        await Context.SaveChangesAsync(ct);
        var id = original.Id;
        Context.ChangeTracker.Clear();
        var request = new SendToStorageRequest
        {
            Building = new BuildingSendToStorageRequest
            {
                Position = new PerformActionPositionRequest { X = 3, Y = 4, Z = 0 }
            },
            Storage = [new StorageDetails { Key = Key }]
        };
        (await new SendToStorage(Context).HandlePacket(request, user.Id, ct))["errorType"]
            .Should().Be((int)GameErrorType.InvalidState);
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(p => p.InventoryItems)
            .Include(p => p.Worlds).ThenInclude(w => w.Objects).SingleAsync(p => p.Id == user.Id, ct);
        saved.Worlds.SelectMany(w => w.Objects).Should().ContainSingle(o => o.Id == id);
        saved.InventoryItems.Should().NotContain(i => i.Name == name && i.StorageType == Key);
    }

    [Fact]
    public async Task PreloadWorld_StoredSnapshotIncludesOriginalMechanicCounters()
    {
        var ct = TestContext.Current.CancellationToken;
        var warehouse = Faker.WorldObject(itemName: "test_inventory_warehouse", className: BuildingClassType.ItemStorage);
        var snapshot = Faker.WorldObject(itemName: "bus_bakery", className: BuildingClassType.Business);
        snapshot.IncrementMechanicCounter("test_storage_counter");
        var user = Faker.Player(world: Faker.World(objects: [warehouse]));
        user.InventoryItems.Add(new InventoryItem("bus_bakery", 1, Key, snapshot));
        await Context.AddAsync(user, ct);
        await Context.SaveChangesAsync(ct);
        Context.ChangeTracker.Clear();

        var response = await new PreloadWorld(Context, Microsoft.Extensions.Logging.Abstractions.NullLogger<PreloadWorld>.Instance)
            .HandlePacket(new PreloadWorldRequest { VisitUserId = user.Snuid, Type = WorldType.Main }, user.Id, ct);
        response["errorType"].Should().Be(0);
        var data = (ASObject)response["data"];
        var player = (ASObject)data["player"];
        var storage = (ASObject)player["storageComponent"];
        var types = (ASObject)storage["m_storage"];
        var bins = (ASObject)types["itemType"];
        var bin = (ASObject)bins[Key];
        var inventory = (ASObject)bin["m_storage"];
        var vector = (List<object?>)inventory["bus_bakery"];
        var obj = (ASObject)vector.Single()!;
        ((ASObject)obj["mechanicData"])["test_storage_counter"].Should().Be(1);
    }

    [Theory]
    [InlineData("load", true)]
    [InlineData("load", false)]
    [InlineData("open", true)]
    [InlineData("open", false)]
    public async Task ReturnToWorld_StorageSnapshotsOnlyForOwner(string action, bool owner)
    {
        var ct = TestContext.Current.CancellationToken;
        var warehouse = Faker.WorldObject(itemName: "test_inventory_warehouse", className: BuildingClassType.ItemStorage);
        var snapshot = Faker.WorldObject(itemName: "bus_bakery", className: BuildingClassType.Business);
        snapshot.IncrementMechanicCounter("test_storage_counter");
        var user = Faker.Player(world: Faker.World(objects: [warehouse]));
        user.InventoryItems.Add(new InventoryItem("bus_bakery", 1, Key, snapshot));
        await Context.AddAsync(user, ct);
        await Context.SaveChangesAsync(ct);
        Context.ChangeTracker.Clear();

        var caller = owner ? user.Id : Guid.NewGuid();
        var response = action == "load"
            ? await new LoadWorld(Context, Microsoft.Extensions.Logging.Abstractions.NullLogger<LoadWorld>.Instance)
                .HandlePacket(new LoadWorldRequest { TargetUsedId = user.Snuid, Type = WorldType.Main }, caller, ct)
            : await new OpenWorld(Context, Microsoft.Extensions.Logging.Abstractions.NullLogger<OpenWorld>.Instance)
                .HandlePacket(new OpenWorldRequest { OwnerId = user.Snuid, WorldType = WorldType.Main, PreloadRequired = true }, caller, ct);
        response["errorType"].Should().Be(0);
        var data = (ASObject)response["data"];
        var player = (ASObject)data["player"];
        var storage = (ASObject)player["storageComponent"];
        var types = (ASObject)storage["m_storage"];
        var bins = (ASObject)types["itemType"];
        var bin = (ASObject)bins[Key];
        var inventory = (ASObject)bin["m_storage"];
        if (owner)
        {
            var vector = (List<object?>)inventory["bus_bakery"];
            var obj = (ASObject)vector.Single()!;
            ((ASObject)obj["mechanicData"])["test_storage_counter"].Should().Be(1);
        }
        else
        {
            inventory.ContainsKey("bus_bakery").Should().BeFalse();
        }

        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(x => x.InventoryItems)
            .ThenInclude(x => x.StoredObject).SingleAsync(x => x.Id == user.Id, ct);
        saved.InventoryItems.Should().ContainSingle(x => x.Name == "bus_bakery" && x.StorageType == Key)
            .Which.StoredObject.Should().NotBeNull();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SnapshotStillInAnotherWorld_IsNotTransferred(bool anotherPlayer)
    {
        var ct = TestContext.Current.CancellationToken;
        var snapshot = Faker.WorldObject(itemName: "bus_bakery", className: BuildingClassType.Business, x: 7, y: 8);
        var user = Faker.Player(world: Faker.World());
        var foreignWorld = Faker.World(type: WorldType.Downtown, objects: [snapshot]);
        var owner = anotherPlayer ? Faker.Player(world: Faker.World()) : user;
        owner.Worlds.Add(foreignWorld);
        user.InventoryItems.Add(new InventoryItem("bus_bakery", 1, Key, snapshot));
        await Context.AddAsync(user, ct);
        if (anotherPlayer) await Context.AddAsync(owner, ct);
        await Context.SaveChangesAsync(ct);
        var id = snapshot.Id;
        var worldId = foreignWorld.Id;
        Context.ChangeTracker.Clear();

        var result = await new PlaceFromStorage(Context).HandlePacket(Request("bus_bakery"), user.Id, ct);
        result["errorType"].Should().Be((int)GameErrorType.InvalidState);
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(p => p.InventoryItems).ThenInclude(i => i.StoredObject)
            .Include(p => p.Worlds).ThenInclude(w => w.Objects).SingleAsync(p => p.Id == user.Id, ct);
        saved.InventoryItems.Should().ContainSingle(i => i.Name == "bus_bakery" && i.StorageType == Key)
            .Which.StoredObject!.Id.Should().Be(id);
        saved.Worlds.Single(w => w.Type == WorldType.Main).Objects.Should().NotContain(o => o.Id == id);
        var original = await Context.Set<World>().Include(w => w.Objects).SingleAsync(w => w.Id == worldId, ct);
        original.Objects.Should().ContainSingle(o => o.Id == id).Which.X.Should().Be(7);
    }

    [Theory]
    [InlineData("contents")]
    [InlineData("slots")]
    [InlineData("free-item")]
    [InlineData("contract")]
    public async Task StaticDecorationWithDependentOrScalarState_IsNotReducedToQuantity(string state)
    {
        var ct = TestContext.Current.CancellationToken;
        var original = Faker.WorldObject(itemName: "deco_tree", className: BuildingClassType.Decoration, x: 3, y: 4);
        switch (state)
        {
            case "contents": original.AddToStorage("deco_tree", 2); break;
            case "slots": original.FillSlot(0, "deco_tree", 1); break;
            case "free-item": original.MarkFreeItemGiven(); break;
            case "contract": original.ContractName = "test_contract"; break;
        }
        var user = Faker.Player(world: Faker.World(objects: [original]));
        await Context.AddAsync(user, ct);
        await Context.SaveChangesAsync(ct);
        var id = original.Id;
        Context.ChangeTracker.Clear();
        var request = new SendToStorageRequest
        {
            Building = new BuildingSendToStorageRequest { Position = new PerformActionPositionRequest { X = 3, Y = 4, Z = 0 } },
            Storage = [new StorageDetails { Key = Key }]
        };
        (await new SendToStorage(Context).HandlePacket(request, user.Id, ct))["errorType"]
            .Should().Be((int)GameErrorType.InvalidState);
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(p => p.InventoryItems)
            .Include(p => p.Worlds).ThenInclude(w => w.Objects).SingleAsync(p => p.Id == user.Id, ct);
        var obj = saved.Worlds.SelectMany(w => w.Objects).Should().ContainSingle(o => o.Id == id).Which;
        saved.InventoryItems.Should().NotContain(i => i.StorageType == Key);
        await Context.Entry(obj).Collection(o => o.StorageItems).LoadAsync(ct);
        await Context.Entry(obj).Collection(o => o.Slots).LoadAsync(ct);
        switch (state)
        {
            case "contents": obj.StorageItems.Should().ContainSingle().Which.Amount.Should().Be(2); break;
            case "slots": obj.Slots.Should().ContainSingle().Which.ItemName.Should().Be("deco_tree"); break;
            case "free-item": obj.GivenFreeItem.Should().BeTrue(); break;
            case "contract": obj.ContractName.Should().Be("test_contract"); break;
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1234567890123456789012345678901234567890123456789012345678901234567")]
    public async Task InvalidStorageKeyIsRejectedInBothDirections(string? key)
    {
        var ct = TestContext.Current.CancellationToken;
        var store = new SendToStorageRequest { Storage = key is null ? [] : [new StorageDetails { Key = key }] };
        var restore = Request("deco_tree");
        restore.Storage = store.Storage;
        (await new SendToStorage(Context).HandlePacket(store, Guid.NewGuid(), ct))["errorType"]
            .Should().Be((int)GameErrorType.InvalidData);
        (await new PlaceFromStorage(Context).HandlePacket(restore, Guid.NewGuid(), ct))["errorType"]
            .Should().Be((int)GameErrorType.InvalidData);
    }

    [Theory]
    [InlineData("child")]
    [InlineData("alias")]
    [InlineData("overflow")]
    [InlineData("construction")]
    [InlineData("missing")]
    public async Task UnsafeSendLeavesMapAndInventoryUntouched(string state)
    {
        var ct = TestContext.Current.CancellationToken;
        var original = Faker.WorldObject(itemName: "deco_tree",
            className: state == "construction" ? BuildingClassType.ConstructionSite : BuildingClassType.Decoration,
            x: 3, y: 4, worldFlatId: 1);
        var user = Faker.Player(world: Faker.World(objects: [original]));
        if (state == "child")
        {
            var child = Faker.WorldObject(itemName: "deco_tree", className: BuildingClassType.Decoration, x: 5, y: 6, worldFlatId: 2);
            child.StoreIn(1,0);
            user.Worlds.Single().Objects.Add(child);
        }
        if (state == "alias") user.InventoryItems.Add(new InventoryItem("deco_tree",1,Key,original));
        if (state == "overflow") user.InventoryItems.Add(new InventoryItem("deco_tree",int.MaxValue,Key));
        await Context.AddAsync(user, ct);
        await Context.SaveChangesAsync(ct);
        var id = original.Id;
        Context.ChangeTracker.Clear();
        var store = new SendToStorageRequest
        {
            Building = new BuildingSendToStorageRequest { Position = new PerformActionPositionRequest { X = state == "missing" ? 9999 : 3, Y = 4, Z = 0 } },
            Storage = [new StorageDetails { Key = Key }]
        };
        (await new SendToStorage(Context).HandlePacket(store, user.Id, ct))["errorType"]
            .Should().Be((int)GameErrorType.InvalidState);
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(p=>p.Worlds).ThenInclude(w=>w.Objects)
            .Include(p=>p.InventoryItems).ThenInclude(i=>i.StoredObject).SingleAsync(p=>p.Id==user.Id,ct);
        saved.Worlds.SelectMany(w=>w.Objects).Should().ContainSingle(o=>o.Id==id).Which.X.Should().Be(3);
        if (state=="child") saved.Worlds.SelectMany(w=>w.Objects).Should().ContainSingle(o=>o.StoredInId==1);
        if (state=="alias") saved.InventoryItems.Should().ContainSingle(i=>i.StorageType==Key).Which.StoredObject!.Id.Should().Be(id);
        else if (state=="overflow") saved.InventoryItems.Should().ContainSingle(i=>i.StorageType==Key).Which.Amount.Should().Be(int.MaxValue);
        else saved.InventoryItems.Should().NotContain(i=>i.StorageType==Key);
    }
}
