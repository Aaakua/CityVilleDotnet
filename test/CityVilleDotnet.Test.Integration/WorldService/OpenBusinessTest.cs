using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class OpenBusinessTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private static OpenBusinessRequest CreateOpenBusinessRequest(int id)
    {
        return new OpenBusinessRequest
        {
            Building = new BuildingOpenBusiness { Id = id }
        };
    }

    [Fact]
    public async Task OpenBusiness_ClosedBusiness_ConsumesGoodsWithoutEnergyCost()
    {
        var business = Faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        var world = Faker.World(objects: [business]);
        var player = Faker.Player(world: world);
        player.SetGoods(100);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var energyBefore = player.Energy;
        var handler = new OpenBusiness(Context);

        var response = await handler.HandlePacket(CreateOpenBusinessRequest(business.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var updatedBusiness = await Context.Set<WorldObject>().FirstAsync(x => x.Id == business.Id, TestContext.Current.CancellationToken);

        updatedBusiness.State.Should().Be(WorldObjectState.Open);
        updatedBusiness.Visits.Should().Be(0);
        player.Goods.Should().Be(85);
        player.Energy.Should().Be(energyBefore);
    }

    [Fact]
    public async Task OpenBusiness_NotEnoughGoods_ThrowsNotEnoughMoney()
    {
        var business = Faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        var world = Faker.World(objects: [business]);
        var player = Faker.Player(world: world);
        player.SetGoods(14);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new OpenBusiness(Context);

        var act = () => handler.HandlePacket(CreateOpenBusinessRequest(business.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<DomainException>()).Which.Reason.Should().Be(GameErrorType.NotEnoughMoney);
    }

    [Theory]
    [InlineData(WorldObjectState.Open)]
    [InlineData(WorldObjectState.ClosedHarvestable)]
    public async Task OpenBusiness_StaleRequestDoesNotDebitGoods(WorldObjectState state)
    {
        var business=Faker.WorldObject(itemName:"test_bus_goods",className:BuildingClassType.Business,state:state);
        var player=Faker.Player(world:Faker.World(objects:[business]));
        player.SetGoods(100);
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var energy=player.Energy;
        var response=await new OpenBusiness(Context).HandlePacket(CreateOpenBusinessRequest(business.WorldFlatId),player.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)GameErrorType.InvalidState,Convert.ToInt32(response["errorType"]));
        Assert.Equal(100,player.Goods);
        Assert.Equal(energy,player.Energy);
        Assert.Equal(state,business.State);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var stored=await Context.Set<Player>().Include(x=>x.Worlds).ThenInclude(x=>x.Objects).FirstAsync(x=>x.Id==player.Id,TestContext.Current.CancellationToken);
        Assert.Equal(100,stored.Goods);
        Assert.Equal(state,stored.GetWorld().GetBuildingById(business.WorldFlatId)!.State);
    }

    [Fact]
    public void VisitsRejectNegativeWithoutChangingState()
    {
        var business=Faker.WorldObject(itemName:"test_bus_goods",className:BuildingClassType.Business,state:WorldObjectState.Open);
        var before=business.Visits;
        Assert.False(business.UpdateVisits(-1));
        Assert.Equal(before,business.Visits);
        Assert.Equal(WorldObjectState.Open,business.State);
    }

    [Fact]
    public void VisitsRejectOverflowAgainstExistingCustomerCount()
    {
        var business=Faker.WorldObject(itemName:"test_bus_goods",className:BuildingClassType.Business,state:WorldObjectState.Open);
        Assert.True(business.UpdateVisits(1));
        var before=business.Visits;
        Assert.False(business.UpdateVisits(int.MaxValue));
        Assert.Equal(before,business.Visits);
        Assert.Equal(WorldObjectState.Open,business.State);
        Assert.True(business.UpdateVisits(14));
        Assert.Equal(15,business.Visits);
        Assert.Equal(WorldObjectState.ClosedHarvestable,business.State);
    }

    [Fact]
    public void StoredBusinessCannotReceiveMapCustomerVisits()
    {
        var business=Faker.WorldObject(itemName:"test_bus_goods",className:BuildingClassType.Business,state:WorldObjectState.Open);
        business.StoreIn(123,0);
        var before=business.Visits;
        Assert.False(business.UpdateVisits(15));
        Assert.Equal(before,business.Visits);
        Assert.Equal(WorldObjectState.Open,business.State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpenBusiness_IneligibleTargetPreservesGoods(bool stored)
    {
        var building=Faker.WorldObject(itemName:stored?"test_bus_goods":"res_cottage3",
            className:stored?BuildingClassType.Business:BuildingClassType.Residence,
            state:WorldObjectState.Closed,worldFlatId:5);
        if(stored)building.StoreIn(123,0);
        var player=Faker.Player(world:Faker.World(objects:[building]));
        player.SetGoods(100);
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var result=await new OpenBusiness(Context).HandlePacket(CreateOpenBusinessRequest(5),player.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)GameErrorType.InvalidState,Convert.ToInt32(result["errorType"]));
        Assert.Equal(100,player.Goods);
        Assert.Equal(WorldObjectState.Closed,building.State);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var saved=await Context.Set<Player>().Include(x=>x.Worlds).ThenInclude(x=>x.Objects).FirstAsync(x=>x.Id==player.Id,TestContext.Current.CancellationToken);
        Assert.Equal(100,saved.Goods);
        Assert.Equal(WorldObjectState.Closed,saved.GetWorld().GetBuildingById(5)!.State);
    }

    [Theory]
    [InlineData(10,4, false,10,4)]
    [InlineData(10,5, true,0,0)]
    [InlineData(15,5, true,0,5)]
    [InlineData(0,15, true,0,0)]
    public async Task OpenBusiness_MixedGoodsSupplyIsAtomic(int goods,int premium,bool success,int expectedGoods,int expectedPremium)
    {
        var business=Faker.WorldObject(itemName:"test_bus",className:BuildingClassType.Business,state:WorldObjectState.Closed);
        var player=Faker.Player(world:Faker.World(objects:[business]));
        player.SetGoods(goods);player.SetPremiumGoods(premium);
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var handler=new OpenBusiness(Context);
        var request=CreateOpenBusinessRequest(business.WorldFlatId);
        if(success)
        {
            var response=await handler.HandlePacket(request,player.Id,TestContext.Current.CancellationToken);
            Assert.Equal(0,Convert.ToInt32(response["errorType"]));
        }
        else
        {
            var ex=await Assert.ThrowsAsync<DomainException>(()=>handler.HandlePacket(request,player.Id,TestContext.Current.CancellationToken));
            Assert.Equal(GameErrorType.NotEnoughMoney,ex.Reason);
        }
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var saved=await Context.Set<Player>().Include(x=>x.Worlds).ThenInclude(x=>x.Objects)
            .FirstAsync(x=>x.Id==player.Id,TestContext.Current.CancellationToken);
        Assert.Equal(expectedGoods,saved.Goods);Assert.Equal(expectedPremium,saved.PremiumGoods);
        Assert.Equal(success?WorldObjectState.Open:WorldObjectState.Closed,saved.GetWorld().GetBuildingById(business.WorldFlatId)!.State);
    }
}
