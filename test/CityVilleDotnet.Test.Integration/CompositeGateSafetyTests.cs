using CityVilleDotnet.Common.Settings.GameSettings;

namespace CityVilleDotnet.Test.Integration;

public sealed class CompositeGateSafetyTests
{
    private static GatesItem Gate(string name,string type,params string[] keys) =>
        new(){Name=name,Type=type,Keys=keys.Select(k=>(GateKey?)new GateKey{Name=k,Amount=1}).ToList()};
    private static GameItem Item(params GatesItem[] gates) =>
        new(){Name="synthetic",Type="decoration",Commodity=[],MasteryItems=[],Gates=new GatesContainer{Gates=gates.ToList()}};

    [Fact]
    public void SharedChildPreservesOrderAndMultiplicity()
    {
        var item=Item(Gate("root","composite","a","b","a"),Gate("a","inventory","first"),Gate("b","inventory","second"));
        Assert.Equal(new[]{"first","second","first"},item.GetInventoryGateKeys("root").Select(k=>k.Name));
    }

    [Theory]
    [InlineData("root")]
    [InlineData("child")]
    public void InventoryCycleFailsExplicitly(string target)
    {
        var item=Item(Gate("root","composite",target),Gate("child","composite","root"));
        Assert.Throws<InvalidOperationException>(()=>item.GetInventoryGateKeys("root"));
    }

    [Theory]
    [InlineData("composite")]
    [InlineData("composite_recipe")]
    public void OverrideCycleFailsExplicitly(string type)
    {
        var item=Item(Gate("root",type,"child"),Gate("child",type,"root"));
        Assert.Throws<InvalidOperationException>(()=>item.GetGateOverrideTables("root"));
    }

    [Fact]
    public void MissingAndNonInventoryChildrenKeepOriginalBehavior()
    {
        var item=Item(Gate("root","composite","absent","coupon","material"),
            Gate("coupon","coupon","token"),Gate("material","inventory","wood"));
        Assert.Equal("wood",Assert.Single(item.GetInventoryGateKeys("root")).Name);
        Assert.Empty(item.GetInventoryGateKeys("absent"));
    }
}
