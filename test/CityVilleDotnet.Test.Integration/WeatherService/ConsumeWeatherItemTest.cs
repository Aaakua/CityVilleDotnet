using CityVilleDotnet.Api.Services.WeatherService;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.WeatherService;

[Collection("Database")]
public sealed class ConsumeWeatherItemTest(DatabaseFixture fixture):IntegrationTest(fixture)
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task UmbrellaHelpConsumesExactlyOneAndAdvancesOnlyMatchingWeatherQuest(int amount)
    {
        var user=Faker.Player();
        if(amount>0)user.AddItem(ConsumeWeatherItem.Umbrella,amount);
        user.Quests.Add(Faker.Quest(name:"qm_test_weather",length:2));
        var gold=user.Gold;var energy=user.Energy;
        await Context.AddAsync(user,TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
        var response=await new ConsumeWeatherItem(Context).HandlePacket([],user.Id,TestContext.Current.CancellationToken);
        Assert.Equal((int)(amount>0?GameErrorType.NoError:GameErrorType.InvalidState),Convert.ToInt32(response["errorType"]));
        Context.ChangeTracker.Clear();
        var stored=await Context.Set<Player>().Include(x=>x.InventoryItems).Include(x=>x.Quests).FirstAsync(x=>x.Id==user.Id,TestContext.Current.CancellationToken);
        Assert.Equal(Math.Max(0,amount-1),stored.CountInventoryItem(ConsumeWeatherItem.Umbrella));
        Assert.Equal(gold+(amount>0?25:0),stored.Gold);
        Assert.Equal(energy,stored.Energy);
        Assert.Equal(new[]{amount>0?1:0,0},stored.Quests.Single(q=>q.Name=="qm_test_weather").Progress);
    }
}
