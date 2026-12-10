using AwesomeAssertions;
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

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class PlaceFromStorageTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const string Item = "res_cottage3";
    private const string Key = "test_storage";

    private static PlaceFromStorageRequest Request() => new()
    {
        Building = new BuildingPlaceFromStorageRequest
        {
            ItemName = Item,
            Position = new PerformActionPositionRequest { X = 10, Y = 20, Z = 0 },
            Direction = 1
        },
        Storage = [new StorageDetails { Key = Key }]
    };

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(2, true)]
    public async Task UnrestorableEntry_PreservesInventoryAndWorld(int amount, bool hasObject)
    {
        var player = Faker.Player(world: Faker.World(objects: []));
        var stored = hasObject ? Faker.WorldObject(itemName: Item, className: BuildingClassType.Residence) : null;
        player.AddItem(Item, amount, Key, stored);
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new PlaceFromStorage(Context).HandlePacket(Request(), player.Id, TestContext.Current.CancellationToken);
        response["errorType"].Should().Be((int)GameErrorType.InvalidState);
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<Player>().Include(p => p.InventoryItems).ThenInclude(i => i.StoredObject)
            .Include(p => p.Worlds).ThenInclude(w => w.Objects)
            .FirstAsync(p => p.Id == player.Id, TestContext.Current.CancellationToken);
        var entry = saved.InventoryItems.Single(i => i.Name == Item && i.StorageType == Key);
        entry.Amount.Should().Be(amount);
        (entry.StoredObject is not null).Should().Be(hasObject);
        saved.GetWorld().Objects.Should().BeEmpty();
    }
}
