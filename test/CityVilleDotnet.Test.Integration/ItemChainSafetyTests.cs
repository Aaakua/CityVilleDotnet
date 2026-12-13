using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;

namespace CityVilleDotnet.Test.Integration;
public sealed class ItemChainSafetyTests
{
    private static GameItem Item(string name,string? parent=null,string? upgrade=null) => new()
    {
        Name=name,Type="decoration",DerivesFrom=parent,
        Upgrade=upgrade is null?null:new UpgradeItem{Name=upgrade},Commodity=[],Gates=null,MasteryItems=[]
    };

    [Fact]
    public void AcyclicChainsRetainOriginalOrderAndMissingTargetBehavior()
    {
        var items=new Dictionary<string,GameItem>{["a"]=Item("a",upgrade:"b"),["b"]=Item("b",parent:"a",upgrade:"missing")};
        Assert.Equal(new[]{"a","b"},GameSettingsManager.ResolveUpgradeChain("a",x=>items.GetValueOrDefault(x)));
        Assert.Empty(GameSettingsManager.ResolveUpgradeChain("missing",x=>items.GetValueOrDefault(x)));
        Assert.Same(items["a"],GameItem.ResolveDerivationRoot(items["b"],x=>items.GetValueOrDefault(x)));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("b")]
    public void CyclicUpgradeIsRejected(string target)
    {
        var items=new Dictionary<string,GameItem>{["a"]=Item("a",upgrade:target),["b"]=Item("b",upgrade:"a")};
        Assert.Throws<InvalidOperationException>(()=>GameSettingsManager.ResolveUpgradeChain("a",x=>items.GetValueOrDefault(x)));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("b")]
    public void CyclicDerivationIsRejected(string parent)
    {
        var items=new Dictionary<string,GameItem>{["a"]=Item("a",parent),["b"]=Item("b","a")};
        Assert.Throws<InvalidOperationException>(()=>GameItem.ResolveDerivationRoot(items["a"],x=>items.GetValueOrDefault(x)));
    }

    [Fact]
    public void MissingParentKeepsLastKnownItem()
    {
        var item=Item("a","missing");
        Assert.Same(item,GameItem.ResolveDerivationRoot(item,_=>null));
    }

    [Fact]
    public void DeepDerivationDoesNotUseCallStack()
    {
        var items=Enumerable.Range(0,10000).ToDictionary(i=>i.ToString(),i=>Item(i.ToString(),i==0?null:(i-1).ToString()));
        Assert.Same(items["0"],GameItem.ResolveDerivationRoot(items["9999"],x=>items.GetValueOrDefault(x)));
    }
}
