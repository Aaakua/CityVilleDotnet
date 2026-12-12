using CityVilleDotnet.Api.Services.UserService;
using FluorineFx;

namespace CityVilleDotnet.Test.Integration;

public sealed class ProcessVisitsBatchTests
{
    private static ASObject Actions(params int[] counts)
    {
        var actions = new ASObject();
        for (var i = 0; i < counts.Length; i++)
            actions[i.ToString()] = new ASObject { ["count"] = counts[i] };
        return actions;
    }

    [Fact]
    public void AggregatesActionsPerObjectAndPreservesZero()
    {
        var visits = ProcessVisitsBatch.CollectVisits(new ASObject
        {
            ["17"] = Actions(2, 3, 0),
            ["18"] = Actions(0),
            ["bad"] = Actions(9),
            ["20"] = "not actions"
        });
        Assert.Equal(2, visits.Count);
        Assert.Equal(5, visits[17]);
        Assert.Equal(0, visits[18]);
    }

    [Fact]
    public void NumericAliasesAggregateUnderSameObjectId()
    {
        var visits = ProcessVisitsBatch.CollectVisits(new ASObject { ["17"] = Actions(2), ["017"] = Actions(3) });
        Assert.Equal(5, Assert.Single(visits).Value);
    }

    [Fact]
    public void RejectsNegativeCountBeforeMutation()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProcessVisitsBatch.CollectVisits(new ASObject { ["17"] = Actions(2, -1) }));
    }

    [Fact]
    public void RejectsOverflowBeforeMutation()
    {
        Assert.Throws<OverflowException>(() => ProcessVisitsBatch.CollectVisits(new ASObject { ["17"] = Actions(int.MaxValue, 1) }));
    }

    [Theory]
    [InlineData(17,18,true,17,2)]
    [InlineData(19,18,true,18,3)]
    [InlineData(19,20,false,-1,0)]
    [InlineData(-1,18,false,-1,9)]
    public void PreservesLookupPriorityAndSentinel(int flatId,int tempId,bool expected,int expectedId,int expectedCount)
    {
        var visits = new Dictionary<int,int> { [17]=2,[18]=3,[-1]=9 };
        Assert.Equal(expected, ProcessVisitsBatch.TryFindVisits(visits,flatId,tempId,out var id,out var count));
        Assert.Equal(expectedId,id);
        Assert.Equal(expectedCount,count);
    }

    [Fact]
    public void IgnoresMissingActionCount()
    {
        var visits = ProcessVisitsBatch.CollectVisits(new ASObject { ["17"] = new ASObject { ["a"] = new ASObject(), ["b"] = "invalid" } });
        Assert.Empty(visits);
    }
}
