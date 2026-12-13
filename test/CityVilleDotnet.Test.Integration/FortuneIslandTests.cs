using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using MacroHandler=CityVilleDotnet.Api.Services.GameMechanicService.MacroObject;

namespace CityVilleDotnet.Test.Integration;

[Collection("Database")]
public class FortuneIslandTests(DatabaseFixture fixture):IntegrationTest(fixture)
{
    private static readonly string[] Keys=["material_keys_arcade_buttons","material_keys_chocolate_fountain","material_keys_light_sculpture","material_keys_lounge_chair","material_keys_outdoor_light"];
    private static readonly string[] ChildIds=["wr0_item","wr1_item","wr2_municipal","wr3_residence","wr4_decoration","wr5_item","wr6_item"];
    private static MacroObjectRequest Request(string operation="performExplode")
    {
        var ids=new ASObject();
        for(var i=0;i<ChildIds.Length;i++)ids[ChildIds[i]]=100+i;
        return new MacroObjectRequest{ObjectId=1,GameMode="GMPlay",Params=new MacroObjectParamsRequest{Operation=operation,TempIds=ids}};
    }
    private async Task<Player> CreatePlayer()
    {
        var owner=Faker.WorldObject(itemName:"macro_keys_dubai",className:BuildingClassType.MechanicMapResource,worldFlatId:1,x:10,y:20);
        var player=Faker.Player(world:Faker.World(objects:[owner]));
        player.SetCash(1000);
        await Context.AddAsync(player,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        return player;
    }
    private async Task<Player> Read(Guid id)
    {
        Context.ChangeTracker.Clear();
        return await Context.Set<Player>().AsSplitQuery().Include(p=>p.InventoryItems)
            .Include(p=>p.Worlds).ThenInclude(w=>w.Objects)
            .Include(p=>p.Worlds).ThenInclude(w=>w.MacroObjects)
            .SingleAsync(p=>p.Id==id,TestContext.Current.CancellationToken);
    }
    [Fact]
    public async Task PurchaseAllFiveMaterialsThenFinishCreatesSevenLinkedObjects()
    {
        var user=await CreatePlayer();
        foreach(var key in Keys)
        {
            var response=await new BuyConsumable(Context).HandlePacket(new BuyConsumableRequest{ItemName=key,Amount=10},user.Id,TestContext.Current.CancellationToken);
            Assert.Equal(0,Convert.ToInt32(response["errorType"]));
            Context.ChangeTracker.Clear();
        }
        var ready=await Read(user.Id);
        Assert.Equal(800,ready.Cash);
        Assert.All(Keys,k=>Assert.Equal(10,ready.CountInventoryItem(k)));
        Context.ChangeTracker.Clear();
        var result=await new MacroHandler(Context).HandlePacket(Request(),user.Id,TestContext.Current.CancellationToken);
        Assert.Equal(0,Convert.ToInt32(result["errorType"]));
        var saved=await Read(user.Id);
        Assert.Equal(800,saved.Cash);
        Assert.All(Keys,k=>Assert.Equal(0,saved.CountInventoryItem(k)));
        var world=saved.GetWorld();
        var macro=Assert.Single(world.MacroObjects);
        Assert.Equal("macro_keys_dubai",macro.ParentItemName);
        Assert.Equal(7,world.Objects.Count);
        Assert.All(world.Objects,o=>Assert.Equal(macro.Name,o.ParentMacroObjectId));
        Assert.DoesNotContain(world.Objects,o=>o.ItemName=="macro_keys_dubai");
        Assert.Equal(16,world.Objects.Single(o=>o.ItemName=="bus_key_dubai_coaster").X);
        Assert.Equal(26,world.Objects.Single(o=>o.ItemName=="bus_key_dubai_coaster").Y);
    }
    [Theory]
    [InlineData("missing-material")]
    [InlineData("missing-map")]
    [InlineData("invalid-map")]
    [InlineData("unknown-operation")]
    [InlineData("missing-mode")]
    [InlineData("unknown-mode")]
    [InlineData("missing-validator")]
    [InlineData("null-params")]
    [InlineData("sentinel-owner")]
    [InlineData("negative-child")]
    [InlineData("sibling-id")]
    public async Task InvalidFinishDoesNotConsumePurchasedMaterials(string scenario)
    {
        var user=await CreatePlayer();
        var ready=await Read(user.Id);
        foreach(var key in Keys)ready.AddItem(key,scenario=="missing-material"&&key==Keys[0]?9:10);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var request=Request(scenario=="unknown-operation"?"unknown":"performExplode");
        if(scenario=="missing-map")request.Params.TempIds=null;
        if(scenario=="invalid-map")request.Params.TempIds![ChildIds[0]]="invalid";
        if(scenario=="missing-mode")request.GameMode="";
        if(scenario=="unknown-mode")request.GameMode="unknown_mode";
        if(scenario=="missing-validator")request.Params.Operation="placeCandidate";
        if(scenario=="null-params")request.Params=null!;
        if(scenario=="sentinel-owner")request.ObjectId=-1;
        if(scenario=="negative-child")request.Params.TempIds![ChildIds[0]]=-2;
        if(scenario=="sibling-id")request.Params.TempIds![ChildIds[0]]=ready.GetWorld().NextBuildingId+1;
        var result=await new MacroHandler(Context).HandlePacket(request,user.Id,TestContext.Current.CancellationToken);
        Assert.NotEqual(0,Convert.ToInt32(result["errorType"]));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var saved=await Read(user.Id);
        Assert.All(Keys,k=>Assert.Equal(scenario=="missing-material"&&k==Keys[0]?9:10,saved.CountInventoryItem(k)));
        Assert.Empty(saved.GetWorld().MacroObjects);
        Assert.Equal("macro_keys_dubai",Assert.Single(saved.GetWorld().Objects).ItemName);
    }
    [Theory]
    [InlineData(1,10)]
    [InlineData(2,9)]
    [InlineData(int.MaxValue,0)]
    [InlineData(-1,0)]
    public async Task InvalidPurchaseDoesNotDebitCash(int amount,int owned)
    {
        var user=await CreatePlayer();
        var player=await Read(user.Id);
        if(owned>0)player.AddItem(Keys[0],owned);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var result=await new BuyConsumable(Context).HandlePacket(new BuyConsumableRequest{ItemName=Keys[0],Amount=amount},user.Id,TestContext.Current.CancellationToken);
        Assert.NotEqual(0,Convert.ToInt32(result["errorType"]));
        var saved=await Read(user.Id);
        Assert.Equal(1000,saved.Cash);
        Assert.Equal(owned,saved.CountInventoryItem(Keys[0]));
    }
}
