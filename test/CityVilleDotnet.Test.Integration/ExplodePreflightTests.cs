using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;

namespace CityVilleDotnet.Test.Integration;

[Collection("Database")]
public class ExplodePreflightTests(DatabaseFixture fixture):IntegrationTest(fixture)
{
    [Theory]
    [InlineData("valid",true)]
    [InlineData("empty",true)]
    [InlineData("sentinel",true)]
    [InlineData("duplicate",false)]
    [InlineData("boolean",false)]
    [InlineData("fraction",false)]
    [InlineData("missing",false)]
    [InlineData("overflow",false)]
    public void PreflightDoesNotChangeWorldOrInventory(string scenario,bool expected)
    {
        var owner=Faker.WorldObject(itemName:"macro_keys_dubai",className:BuildingClassType.MechanicMapResource,worldFlatId:1,x:scenario=="overflow"?int.MaxValue:10,y:20);
        var world=Faker.World(objects:[owner]);var player=Faker.Player(world:world);
        var rect=GameSettingsManager.Instance.GetWorldRect("macro_dubai_rect")!;
        var raw=new ASObject();
        if(scenario!="empty"){
            raw["wr0_item"]=scenario=="sentinel"?-1:100;
            raw["wr1_item"]=scenario switch {"duplicate"=>100,"sentinel"=>-1,"boolean"=>true,"fraction"=>1.5,_=>101};
        }
        var next=world.NextBuildingId;
        Assert.Equal(expected,ExplodePreflight.TryPrepare(world,owner,rect,scenario=="missing"?null:raw,out _));
        Assert.Same(owner,Assert.Single(world.Objects));
        Assert.Equal(next,world.NextBuildingId);
    }
}
