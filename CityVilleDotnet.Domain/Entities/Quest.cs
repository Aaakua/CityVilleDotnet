using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Common.Settings;
using System.Text.Json.Serialization;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public class Quest
{
    public Quest(string name, int[] progress, int[] purchased, QuestType questType)
    {
        Name = name;
        Progress = progress;
        Purchased = purchased;
        QuestType = questType;
        CreatedAt = ServerUtils.GetCurrentDateTime();
        Order = 999;
    }

    public Quest()
    {
    }

    public int Id { get; private set; }

    public string Name { get; set; } = string.Empty;

    public int[] Progress { get; set; } = [];

    public int[] Purchased { get; set; } = [];

    public QuestType QuestType { get; set; }

    public int Order { get; private set; }

    public QuestLocation Location { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public static Quest Create(string name, int length, QuestType questType)
    {
        return new Quest(name, new int[length], new int[length], questType);
    }

    public bool IsCompleted()
    {
        var questItem = QuestSettingsManager.Instance.GetItem(Name);

        if (questItem is null) return false;

        var tasks = questItem.Tasks.Tasks;
        if (Progress.Length != tasks.Count || Purchased.Length != tasks.Count) return false;

        for (var i = 0; i < tasks.Count; i++)
        {
            if (!int.TryParse(tasks[i].Total, out var required) || required < 0 ||
                (long)Progress[i] + Purchased[i] < required)
                return false;
        }

        return true;
    }

    // Preserve existing counters when the quest definition gains or loses tasks.
    public void EnsureTaskCount(int count)
    {
        if (Progress.Length != count)
        {
            var progress = Progress;
            Array.Resize(ref progress, count);
            Progress = progress;
        }
        if (Purchased.Length != count)
        {
            var purchased = Purchased;
            Array.Resize(ref purchased, count);
            Purchased = purchased;
        }
    }

    public void ClaimRewards(Player player)
    {
        var questItem = QuestSettingsManager.Instance.GetItem(Name);

        if (questItem?.ResourceModifiers?.Rewards is null) return;

        foreach (var reward in questItem.ResourceModifiers.Rewards)
        {
            if (reward.Gold is not null)
                player.AddCoins(int.Parse(reward.Gold));

            if (reward.Xp is not null)
                player.AddXp(int.Parse(reward.Xp));

            if (reward.Goods is not null)
                player.AddGoods(int.Parse(reward.Goods));

            if (reward.Item is not null)
                player.AddGift(reward.Item, reward.ItemCount);

            if (reward.ItemUnlock is not null)
                player.SetSeenFlag(reward.ItemUnlock);

            if (reward.Energy is not null)
                player.AddEnergy(int.Parse(reward.Energy));

            if (reward.Gas is not null)
            {
                player.AddGas(int.Parse(reward.Gas));
            }

            if (reward.GrantHeadquarters)
                player.GrantCitySamHeadquarters();

            if (reward.Coupon is not null)
                player.GiveCoupon(reward.Coupon);
        }
    }

    public List<Quest> StartSequels()
    {
        var sequels = new List<Quest>();
        var questItem = QuestSettingsManager.Instance.GetItem(Name);

        if (questItem?.Sequels?.Sequels is null) return sequels;

        foreach (var sequel in questItem.Sequels.Sequels)
        {
            var sequelItem = QuestSettingsManager.Instance.GetItem(sequel.Name);

            if (sequelItem is null) continue;

            // TODO: Add support for pending tasks
            var newQuest = Create(sequelItem.Name, sequelItem.Tasks.Tasks.Count, QuestType.Active);

            sequels.Add(newQuest);
        }

        return sequels;
    }

    public void PurchaseProgression(int index)
    {
        var questItem = QuestSettingsManager.Instance.GetItem(Name);

        if (questItem is null) return;

        var tasks = questItem.Tasks.Tasks;
        if (index < 0 || index >= tasks.Count ||
            !int.TryParse(tasks[index].Total, out var requiredAmount) || requiredAmount < 0) return;

        EnsureTaskCount(tasks.Count);
        Purchased[index] = requiredAmount;
    }

    public void SetQuestType(QuestType questType)
    {
        QuestType = questType;
    }

    public void SetOrder(int order, QuestLocation location)
    {
        Order = order;
        Location = location;
    }
}