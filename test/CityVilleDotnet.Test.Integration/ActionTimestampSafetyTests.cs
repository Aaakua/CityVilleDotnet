using CityVilleDotnet.Common.Utils;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Integration;

public sealed class ActionTimestampSafetyTests
{
    [Theory]
    [InlineData(null,0)]
    [InlineData(0L,0)]
    [InlineData(-1L,0)]
    [InlineData(long.MaxValue,0)]
    [InlineData(long.MaxValue/1000+1,0)]
    [InlineData(long.MaxValue/1000,0)]
    [InlineData(1700000001L,0)]
    [InlineData(1699999970L,-30000)]
    [InlineData(1699999900L,-60000)]
    [InlineData(1700000000L,0)]
    public void ActionTimePreservesQueueWindowAndRejectsOverflow(long? seconds,int offset)
    {
        var previous=ServerUtils.TimeProvider;
        try
        {
            ServerUtils.TimeProvider=new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(1700000000L));
            Assert.Equal(1700000000000L+offset,ServerUtils.GetActionTime(seconds));
        }
        finally { ServerUtils.TimeProvider=previous; }
    }
}
