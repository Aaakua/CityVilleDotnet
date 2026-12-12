using CityVilleDotnet.Api.Pages;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Test.Integration;

public sealed class NativeCitySnapshotTests
{
    [Fact]
    public void SnapshotDoesNotChangeSavedObjectsOrExposeDeletedObjects()
    {
        var player = new Player();
        var live = new WorldObject("road", default, null, false, -1, default, 1, null, null, 4, 8, 0, 9);
        var deleted = new WorldObject("removed", default, null, true, -1, default, 0, null, null, 2, 1, 0, 10);
        var stored = new WorldObject("stored", default, null, false, -1, default, 0, null, null, 7, 7, 0, 11);
        stored.StoreIn(9,0);
        var world = new World("test",36,36,30,0,30,100,30,
            [new MapRect { X = -2, Y = 3, Width = 8, Height = 8 }], [live,deleted,stored]);
        var snapshot = NativeCitySnapshot.From(player, world);
        Assert.Equal(1,snapshot.Version);
        Assert.Equal("test",snapshot.CityName);
        Assert.Equal(30,snapshot.Population);
        Assert.Equal(3,world.Objects.Count);
        Assert.Equal(9,stored.StoredInId);
        var item = Assert.Single(snapshot.Objects);
        Assert.Equal(9,item.Id);
        Assert.Equal(4,item.X);
        Assert.Equal(8,item.Y);
        Assert.Equal(1,item.Direction);
        Assert.Equal(-2,Assert.Single(snapshot.Rects).X);
        Assert.True(deleted.Deleted);
    }
}
