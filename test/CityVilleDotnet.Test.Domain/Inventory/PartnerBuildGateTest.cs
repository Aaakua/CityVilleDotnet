using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;

namespace CityVilleDotnet.Test.Domain.Inventory;

[Collection("Domain")]
public class PartnerBuildGateTest
{
    [Fact]
    public void CompositeGate_ResolvesCurrentInventoryMaterialsButNotObjectCounters()
    {
        var item = new GameItem
        {
            Name = "test_partner_build",
            Type = "PartnerBuild",
            Commodity = null!,
            MasteryItems = [],
            Gates = new GatesContainer
            {
                Gates = [
                    new GatesItem { Name = "pre_upgrade", Type = "composite",
                        Keys = [new GateKey { Name = "feed", Amount = 1 },
                            new GateKey { Name = "grind", Amount = 1 },
                            new GateKey { Name = "counter", Amount = 1 }] },
                    new GatesItem { Name = "feed", Type = "mechanic_inventory", Data = "currentInventory",
                        Keys = [new GateKey { Name = "goggles", Amount = 5 }] },
                    new GatesItem { Name = "grind", Type = "mechanic_inventory", Data = "currentInventory",
                        Keys = [new GateKey { Name = "helium", Amount = 3 }] },
                    new GatesItem { Name = "counter", Type = "mechanic_inventory", Data = "other",
                        Keys = [new GateKey { Name = "visits", Amount = 9 }] }
                ]
            }
        };
        var keys = item.GetInventoryGateKeys("pre_upgrade");
        Assert.Collection(keys,
            k => { Assert.Equal("goggles", k.Name); Assert.Equal(5, k.Amount); },
            k => { Assert.Equal("helium", k.Name); Assert.Equal(3, k.Amount); });
    }

    [Fact]
    public void QuestComponent_HidesDuplicateActiveRowsAndAlreadyCompletedNames()
    {
        var quests = new List<CityVilleDotnet.Domain.Entities.Quest>
        {
            CityVilleDotnet.Domain.Entities.Quest.Create("audit_completed_quest", 1, QuestType.Completed),
            CityVilleDotnet.Domain.Entities.Quest.Create("audit_completed_quest", 1, QuestType.Active),
            CityVilleDotnet.Domain.Entities.Quest.Create("audit_active_quest", 1, QuestType.Active),
            CityVilleDotnet.Domain.Entities.Quest.Create("audit_active_quest", 1, QuestType.Active)
        };
        Assert.Equal("audit_active_quest", Assert.Single(quests.ToQuestComponent()).Name);
    }
}
