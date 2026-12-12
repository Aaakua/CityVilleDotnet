using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Integration;

public sealed class PowerStreakSafetyTests
{
    private static WorldObject Station() => new("test_power_station",BuildingClassType.PowerStation,null,false,-1,WorldObjectState.Static,0,null,null,1,1,0,1);

    [Theory]
    [InlineData(10,1,20)]
    [InlineData(20,1,20)]
    [InlineData(21,-1,18)]
    [InlineData(31,-2,15)]
    [InlineData(41,-2,12)]
    public void DecayPreservesStrictBoundaryAndCappedRewardTiers(int seconds,int streak,int energy)
    {
        var previous=ServerUtils.TimeProvider;
        var clock=new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(1700000000));
        ServerUtils.TimeProvider=clock;
        try
        {
            var station=Station();station.Supply(2,[20],0);
            clock.Advance(TimeSpan.FromSeconds(seconds));
            station.UpdateStreakData(10,10,2,[2,3]);
            Assert.Equal(streak,station.StreakLength);
            Assert.Equal(energy,station.EnergyModifier);
            var inactive=station.InactiveTime;
            station.UpdateStreakData(10,10,2,[2,3]);
            Assert.Equal(energy,station.EnergyModifier);Assert.Equal(inactive,station.InactiveTime);
        }
        finally {ServerUtils.TimeProvider=previous;}
    }
    [Fact]
    public void YearsOfIdleTimeCatchUpWithoutPerPeriodLoop()
    {
        var previous=ServerUtils.TimeProvider;
        var clock=new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(1700000000));
        ServerUtils.TimeProvider=clock;
        try
        {
            var station=Station();station.Supply(0,[20],0);
            clock.Advance(TimeSpan.FromDays(3650));
            station.UpdateStreakData(1,1,0,[2,3]);
            Assert.Equal(-315359998,station.StreakLength);
            Assert.Equal(0,station.EnergyModifier);
            Assert.Equal(clock.GetUtcNow().ToUnixTimeSeconds()-1,station.InactiveTime);
        }
        finally {ServerUtils.TimeProvider=previous;}
    }
    [Fact]
    public void SupplyCannotWrapEnergyModifier()
    {
        var station=Station();station.Supply(0,[int.MaxValue],0);
        station.Supply(0,[5],0);
        Assert.Equal(int.MaxValue,station.EnergyModifier);
    }
}
