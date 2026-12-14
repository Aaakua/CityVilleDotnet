using CityVilleDotnet.Common.Global;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.QuestSettings;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Domain.EnumExtensions;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    // Only called after a validated, successful supply. Reload/timer/rejected requests do not count.
    public void RecordStreakSupply(WorldObject obj)
    {
        if (obj.Deleted || obj.StoredInId is not null || obj.StreakLength <= 0) return;
        foreach (var quest in Quests.Where(q => q.QuestType == QuestType.Active))
        {
            var definition = QuestSettingsManager.Instance.GetItem(quest.Name);
            if (definition is null) continue;
            quest.EnsureTaskCount(definition.Tasks.Tasks.Count);
            for (var index = 0; index < definition.Tasks.Tasks.Count; index++)
            {
                var task = definition.Tasks.Tasks[index];
                if (task.Action is not ("countNumAtThisStreak" or "checkStreakEffect") ||
                    !int.TryParse(task.Total, out var required) || required <= 0 ||
                    (long)quest.Progress[index] + quest.Purchased[index] >= required) continue;
                var names = (task.Type ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                if (!names.Contains(obj.ItemName) && !names.Contains(obj.GetDeepItemName())) continue;
                var threshold = task.Streak ?? 1;
                if (threshold <= 0 || quest.Progress[index] < 0 || quest.Purchased[index] < 0) continue;
                if (task.Action == "countNumAtThisStreak" && obj.StreakLength >= threshold)
                    quest.Progress[index]++;
                else if (task.Action == "checkStreakEffect" && required == 1 && obj.EnergyModifier >= threshold)
                    quest.Progress[index] = Math.Max(quest.Progress[index], 1);
            }
        }
    }

    // Requires the addressed world object and every active positive energy modifier
    // or positive streak in the current world to be loaded. No unrelated objectives are recalculated.
    public void RefreshPowerTimers(WorldObject? except = null)
    {
        // Only apply the explicit original load mechanic; do not infer durations
        // from building names or perform a supply on login.
        foreach (var obj in GetWorld().Objects)
        {
            if (obj == except || obj.Deleted || obj.StoredInId is not null ||
                (!obj.ActivationTime.HasValue && !obj.InactiveTime.HasValue)) continue;
            if (obj.ActivationTime.HasValue && obj.InactiveTime.HasValue) continue;
            var item = GameSettingsManager.Instance.GetItem(obj.ItemName);
            var mechanic = item?.Mechanics?.GetMechanicByGameMode("load")?.GetMechanicItemByType("streakData");
            if (item is null || mechanic is null || mechanic.ActiveDuration <= 0 ||
                mechanic.InactiveDuration <= 0 || mechanic.MaxStreakLength < 0) continue;
            int[] negative;
            try { negative = item.GetNegativeStreakRewards(); }
            catch (Exception ex) when (ex is FormatException or OverflowException) { continue; }
            if (negative.Any(n => n < 0)) continue;
            obj.UpdateStreakData(mechanic.ActiveDuration, mechanic.InactiveDuration, mechanic.MaxStreakLength, negative);
        }
    }

    // Both main and Downtown can host this sign. A successful observation may
    // repair a stale task; never clear prior progress just because another world
    // is currently loaded. No free sign, autograph or reward is granted here.
    public void RefreshCitySignObjective()
    {
        var matches=Quests.Where(q=>q.Name=="qf_elder_citysign" && q.QuestType==QuestType.Active).ToArray();
        if(matches.Length!=1) return;
        var definition=QuestSettingsManager.Instance.GetItem("qf_elder_citysign");
        if(definition is null) return;
        var tasks=definition.Tasks.Tasks;
        var indexes=Enumerable.Range(0,tasks.Count).Where(i=>tasks[i].Action=="countWorldObjectByName" &&
            tasks[i].Type=="citySign_2x12_lvl5" && tasks[i].Total=="1").ToArray();
        if(indexes.Length!=1 || !GetWorld().Objects.Any(o=>!o.Deleted && o.StoredInId is null &&
            o.ClassName==BuildingClassType.CitySign && o.ItemName=="citySign_2x12_lvl5")) return;
        var quest=matches[0];quest.EnsureTaskCount(tasks.Count);
        quest.Progress[indexes[0]]=Math.Max(quest.Progress[indexes[0]],1);
    }

    public void RefreshEnergyBonusObjectives()
    {
        int? total = null;
        foreach (var quest in Quests.Where(q => q.QuestType == QuestType.Active))
        {
            var tasks = QuestSettingsManager.Instance.GetItem(quest.Name)?.Tasks.Tasks;
            if (tasks is null || !tasks.Any(t => t.Action is "haveEnergyBonus" or "checkStreakEffect" or "countNumAtThisStreak")) continue;
            quest.EnsureTaskCount(tasks.Count);
            for (var i = 0; i < tasks.Count; i++)
            {
                var task = tasks[i];
                if (!int.TryParse(task.Total, out var required) || required <= 0 ||
                    (long)quest.Progress[i] + quest.Purchased[i] >= required) continue;
                if (task.Action == "haveEnergyBonus")
                {
                    if (!int.TryParse(task.Type, out var threshold) || threshold <= 0) continue;
                    total ??= GetEnergyModifierTotal();
                    quest.Progress[i] = total.Value >= threshold ? 1 : 0;
                }
                else if (task.Action is "checkStreakEffect" or "countNumAtThisStreak")
                {
                    // Snapshot only: multi-supply counters still advance only on accepted supply.
                    if (required != 1 || (task.Streak ?? 1) <= 0) continue;
                    var names = (task.Type ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                    if (names.Length == 0) continue;
                    var value = task.Action == "checkStreakEffect"
                        ? GetWorld().GetStreakEffectByItemNames(names)
                        : GetWorld().CountStreakByItemNames(names);
                    if (value >= (task.Streak ?? 1))
                        quest.Progress[i] = Math.Max(quest.Progress[i], 1);
                }
            }
        }
    }

    // All four original glass factory wings have their own two-quest chain.
    private static bool IsGlassFactoryQuest(string name) => name is
        "q_dtwn_glassfactory_1" or "q_dtwn_glassfactory_2" or
        "q_factory_business_1" or "q_factory_business_2" or
        "q_factory_municipal_1" or "q_factory_municipal_2" or
        "q_factory_residence_1" or "q_factory_residence_2";

    public bool HasActiveGlassFactoryQuest() => Quests.Any(q => q.QuestType == QuestType.Active &&
        IsGlassFactoryQuest(q.Name));

    // Only invoke from handlers that loaded the complete current owned world and inventory.
    // The original factory is Downtown; the same missions are visible in the main city.
    // Switching to the main city must not zero a Downtown objective.
    public void RefreshGlassFactoryObjectives()
    {
        if (!HasActiveGlassFactoryQuest()) return;
        var world = LastPlayedWorldType == WorldType.Downtown ? GetWorldByType(WorldType.Downtown) : null;
        foreach (var quest in Quests.Where(q => q.QuestType == QuestType.Active && IsGlassFactoryQuest(q.Name)))
        {
            var definition = QuestSettingsManager.Instance.GetItem(quest.Name);
            if (definition is null) continue;
            quest.EnsureTaskCount(definition.Tasks.Tasks.Count);
            for (var i = 0; i < definition.Tasks.Tasks.Count; i++)
            {
                var task = definition.Tasks.Tasks[i];
                if (!int.TryParse(task.Total, out var required) || required <= 0 ||
                    quest.Purchased[i] >= required) continue;

                if (task.Action == "checkItemsAtInit" && task.Type == "glass_part_tong")
                    quest.Progress[i] = Math.Min(required, CountInventoryItem("glass_part_tong"));
                else if (world is not null && task.Action == "finishConstructionByName" &&
                    task.Type is "glass_factory_wing_1" or "glass_factory_wing_2" &&
                    world.Objects.Any(o => !o.Deleted && o.StoredInId is null &&
                        o.ClassName != BuildingClassType.ConstructionSite && o.ItemName == task.Type))
                    quest.Progress[i] = Math.Max(quest.Progress[i], 1);
                else if (world is not null && task.Action == "countWorldObjectByName")
                {
                    var names = (task.Type ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                    quest.Progress[i] = Math.Min(required, world.Objects.Count(o => !o.Deleted && o.StoredInId is null &&
                        o.ClassName != BuildingClassType.ConstructionSite && names.Contains(o.ItemName)));
                }
                else if (world is not null && task.Action == "countPlayerResourceByType" && task.Type == "appraisal")
                    quest.Progress[i] = Math.Min(required, (int)world.ToAppraisalSummaryDto()["yield"]);
            }
        }
    }

    public void HandleQuestsProgress(string actionType, string? className = null, string? itemName = null, int amount = 0)
    {
        if (StaticLogger.IsReady()) StaticLogger.Current.LogDebug("Handle quest actionType = {ActionType}, className = {ClassName}, itemName = {ItemName}, amount = {Amount}", actionType, className, itemName, amount);

        var calculatedResults = new Dictionary<string, int>();
        int? energyModifierTotal = null;
        var gameItem = itemName is not null ? GameSettingsManager.Instance.GetItem(itemName) : null;

        foreach (var quest in Quests.Where(x => x.QuestType == QuestType.Active))
        {
            var questItem = QuestSettingsManager.Instance.GetItem(quest.Name);

            if (questItem is null) continue;

            quest.EnsureTaskCount(questItem.Tasks.Tasks.Count);
            var index = -1;

            foreach (var task in questItem.Tasks.Tasks)
            {
                index++;

                if (!int.TryParse(task.Total, out var required) || required < 0) continue;
                if ((long)quest.Progress[index] + quest.Purchased[index] >= required) continue;

                // GameQuestUtility::isQuestTaskAutoComplete
                if (task.AutoComplete)
                {
                    quest.Progress[index] = required;
                    continue;
                }

                var actionTask = task.Action;
                var taskType = task.Type ?? "";
                var splitType = taskType.Contains(',') ? taskType.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) : null;


                // When user performs an action
                if (!string.IsNullOrEmpty(actionType) && actionTask.Equals(actionType))
                {
                    switch (actionType)
                    {
                        case "seenQuest":
                        case "popNews":
                        case "sendTrain":
                        case "acceptTrain":
                        case "welcomeTrain":
                        //case "neighborVisit":
                        case "onValidCityName":
                        case "incrementalExpansionCount":
                        case "expand":
                        case "buildingremodeled":
                        case "citySamHQ":
                        case "sendFranchiseSupply":
                        case "carHarvest":
                        case "isNight":
                        case "unlockCityAtNight":
                            quest.Progress[index] += 1;
                            break;
                        case "countLights":
                            quest.Progress[index] += amount;
                            break;
                        case "craftCollection":
                            if (taskType == "all" || taskType == itemName)
                            {
                                quest.Progress[index] += 1;
                            }

                            break;
                        case "harvestByClass":
                        case "startContractByClass":
                        case "placeByClass":
                        case "harvestBusinessByClass":
                        case "clearByClass":
                        case "openBusinessByClass":
                        case "storeItemByClass":
                        case "finishConstructionByClass":
                        case "instantReadyByClass":
                        case "publicVisitorHelpTypeGlobal":
                        case "giveWeatherItem":
                        case "neighborVisit": // This case is special, if type is empty we accept everything, if not we have to check if it matches who we visit
                        {
                            if (className is null) break;

                            if ((actionType == "neighborVisit" && taskType.Length == 0) || taskType.Equals(className) || (splitType is not null && splitType.Contains(className)))
                                quest.Progress[index] += 1;

                            break;
                        }
                        case "harvestResidenceByName":
                        case "harvestPlotByName":
                        case "openBusinessByName":
                        case "countSupplyItemByName":
                        case "harvestBusinessByName":
                        case "placeBuildingByName":
                        case "sendTourNeighborBusinessByName":
                        case "finishConstructionByName":
                        case "openBusinessByCommodityType":
                        case "transferFromStorageToDisplay":
                        case "travel":
                        case "harvestContractByName":
                        case "harvestItemByName":
                        case "startContractByName":
                        case "moveByName":
                        case "upgradeItemByName":
                        case "acceptTrainByName":
                        {
                            if (itemName is null) break;

                            if (taskType.Equals(itemName) || (splitType is not null && splitType.Contains(itemName)))
                                quest.Progress[index] += 1;

                            break;
                        }
                        case "harvestNeighborResidenceByRegEx":
                        case "harvestResidenceByRegEx":
                        {
                            if (itemName is null) break;
                            try
                            {
                                if (Regex.IsMatch(itemName, taskType, RegexOptions.None, TimeSpan.FromMilliseconds(100)))
                                    quest.Progress[index] += 1;
                            }
                            catch (ArgumentException) { }
                            catch (RegexMatchTimeoutException) { }

                            break;
                        }
                        case "placeByKeyword":
                        case "harvestByKeyword":
                        case "harvestMechanicContractByKeywords":
                        case "harvestMechanicByKeywords":
                        case "harvestBusinessByKeyword":
                        case "openBusinessByKeyword":
                        case "finishConstructionByKeyword":
                        case "storeItemInMechanicUserByKeyword":
                            if (itemName is null || gameItem is null) break;

                            quest.Progress[index] += (splitType ?? [taskType]).Count(gameItem.HasKeyword);

                            break;
                        case "storeItemInMechanicUser":
                            if (gameItem?.Type == taskType)
                            {
                                quest.Progress[index] += 1;
                            }

                            break;
                        case "visitorHelp":
                            // plotHarvest, businessSendTour, ...
                            if (task.Type == className)
                                quest.Progress[index] += 1;

                            break;
                        case "deliver":
                            if (task.Type == itemName)
                                quest.Progress[index] += amount;
                            break;
                        case "incrementalPopulationCount":
                        case "gainLevels":
                            quest.Progress[index] += amount;
                            break;
                        case "capturePreyByID":
                            // itemName is the prey id, className the prey group
                            if (itemName is null) break;

                            if ((taskType == "" || taskType.Equals(itemName) || (splitType is not null && splitType.Contains(itemName))) && (task.GroupId is null || task.GroupId == className))
                                quest.Progress[index] += 1;

                            break;
                    }
                }

                if (actionType == "harvestItemByName" && actionTask == "harvestItemByNameAtNight" && NightModeActive && itemName is not null && (taskType == itemName || splitType?.Contains(itemName) == true))
                {
                    quest.Progress[index] += 1;
                }

                if (actionTask == "isLightLevel")
                {
                    quest.Progress[index] = GetComputedLightLevel();
                    continue;
                }

                // Cross-promo games don't exist anymore
                if (actionTask.StartsWith("checkFarmville2Level") || actionTask.StartsWith("checkChefVilleLevel") || actionTask is "checkXpromoGameLevel" or "checkBubbleSafariLevel")
                {
                    quest.Progress[index] = int.Parse(task.Total);
                    continue;
                }

                if (actionTask == "unlockIncentivizedExpansion")
                {
                    if (Worlds.Any(w => w.Type == LastPlayedWorldType && w.HasCompletedIncentivizedExpansion(splitType ?? [taskType])))
                    {
                        quest.Progress[index] = 1;
                    }

                    continue;
                }

                if (actionTask == "gainLevels" && Level >= GameSettingsManager.Instance.GetSettings().HighestLevel)
                {
                    quest.Progress[index] = int.Parse(task.Total);
                    continue;
                }

                // Glass snapshots are explicitly recalculated only by handlers with complete data.
                if (IsGlassFactoryQuest(quest.Name) && actionTask is "checkItemsAtInit" or "countWorldObjectByName" or "countPlayerResourceByType") continue;

                // Here we can check global values like counting population or buildings

                if (!IsWorldLoaded() || task.Type is null) continue;

                var resultKey = $"{task.Action}_{taskType}";
                var value = 0;

                switch (actionTask)
                {
                    case "countWorldObjectByName":
                        // Unlike the mall-inclusive task below, only placed objects count.
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = GetWorld().CountBuildingByNames(splitType ?? [taskType]);
                        quest.Progress[index] = value;
                        continue;
                    case "countWorldObjectAndInMallsByName":
                    case "countConstructionOrBuildingByName":
                    {
                        //bus_toyota1_zyngage,bus_toyota1_zyngage_2,bus_toyota1_zyngage_3
                        var names = splitType ?? [taskType];

                        if (!calculatedResults.TryGetValue(resultKey, out value))
                        {
                            value = actionTask.Equals("countConstructionOrBuildingByName")
                                ? names.Sum(x => GetWorld().CountConstructionOrBuildingByName(x))
                                : names.Sum(x => GetWorld().CountBuildingByName(x));

                            calculatedResults[resultKey] = value;
                        }

                        quest.Progress[index] = value;

                        continue;
                    }
                    case "countUniqueWorldObjectsByName":
                    {
                        // The original utility separates groups with |, alternatives with comma.
                        // Its primary group alone satisfies three points; otherwise count each other group once.
                        var groups = taskType.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                        bool HasGroup(string group) => group.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                            .Any(name => GetWorld().CountBuildingByName(name) > 0);
                        quest.Progress[index] = groups.Length == 0 ? 0 : HasGroup(groups[0]) ? 3 : groups.Skip(1).Count(HasGroup);
                        continue;
                    }
                    case "countCompletedBuildingByName":
                    {
                        var names = splitType ?? [taskType];

                        if (!calculatedResults.TryGetValue(resultKey, out value))
                        {
                            calculatedResults[resultKey] = value = Math.Max(names.Sum(x => GetWorld().CountCompletedBuildingByName(x)), 0);
                        }

                        quest.Progress[index] = value;
                        continue;
                    }
                    case "countWorldObjectByRegEx":
                    {
                        try
                        {
                            if (!calculatedResults.TryGetValue(resultKey, out value))
                                calculatedResults[resultKey] = value = GetWorld().CountBuildingByRegex(task.Type);
                        }
                        catch (ArgumentException) { continue; }
                        catch (RegexMatchTimeoutException) { continue; }

                        quest.Progress[index] = value;
                        continue;
                    }
                    case "countUpgradeItemByRootName":
                    {
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                        {
                            var roots = splitType ?? [taskType];
                            var descendants = roots
                                .SelectMany(root => GameSettingsManager.Instance.GetOrderedUpgradeChainByRoot(root).Skip(1))
                                .ToList();

                            value = descendants.Count > 0 ? GetWorld().CountBuildingByNames(descendants) : 0;
                            calculatedResults[resultKey] = value;
                        }

                        quest.Progress[index] = value;
                        continue;
                    }
                    case "countPlayerResourceByType":
                        quest.Progress[index] = task.Type switch
                        {
                            // population,ghost
                            "population" => GetWorld().GetCurrentPopulation(),
                            "coin" => Gold,
                            "goods" => Goods,
                            "premium_goods" => PremiumGoods,
                            "appraisal" => (int)GetWorld().ToAppraisalSummaryDto()["yield"],
                            _ => 0
                        };

                        continue;
                    case "countCollectableByName":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = CountCollectableByName(task.Type);

                        quest.Progress[index] = value;
                        continue;
                    case "isQuestCompleted":
                        quest.Progress[index] = Quests.Any(q => q.Name == task.Type && q.QuestType == QuestType.Completed) ? 1 : 0;
                        continue;
                    case "countPlayerMapExpansions":
                        quest.Progress[index] = ExpansionsPurchased;
                        continue;
                    case "countPlayerCropMasteryByType":
                    {
                        var names = splitType ?? [taskType];

                        if (names.Length > 0 && names.All(n => !string.IsNullOrWhiteSpace(n)))
                            quest.Progress[index] = names.Max(GetMasteryLevel);
                        continue;
                    }
                    case "countStorageObjectsByType":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = CountStorageItemsByType(task.Type);

                        quest.Progress[index] = value;
                        continue;
                    case "countCrewByItemName":
                    {
                        var names = splitType ?? [taskType];

                        quest.Progress[index] = names.Sum(x => GetWorld().CountCrewMembersByItemName(x));
                        continue;
                    }
                    case "completeCollectionByName":
                    {
                        var names = splitType ?? [taskType];

                        quest.Progress[index] = names.Any(HasCompletedOrTradedInCollection) ? 1 : 0;
                        continue;
                    }
                    case "checkItemsAtInit": // GameQuestUtility: current owned inventory, without consuming it
                    case "haveInventoryItems":
                    {
                        var names = splitType ?? [taskType];

                        quest.Progress[index] = names.Sum(CountInventoryItem);
                        continue;
                    }
                    case "haveEnergyBonus":
                        if (int.TryParse(taskType, out var energyBonus) && energyBonus > 0)
                        {
                            energyModifierTotal ??= GetEnergyModifierTotal();
                            quest.Progress[index] = energyModifierTotal.Value >= energyBonus ? 1 : 0;
                        }
                        continue;
                    case "countWorldObjectByKeyword":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = GetWorld().CountWorldObjectByKeyword(task.Type);

                        quest.Progress[index] = value;
                        continue;
                    case "countSlottedContainerObjects":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                        {
                            calculatedResults[resultKey] = value = GetWorld().GetMaxStoredObjectsByClass(taskType);
                        }

                        quest.Progress[index] = value;
                        continue;
                    case "checkThemeparkSlots":
                    {
                        var slots = new List<int>();
                        var valid = true;
                        foreach (var token in task.Slots?.Split(',') ?? [])
                        {
                            if (!int.TryParse(token, out var slot)) { valid = false; break; }
                            slots.Add(slot);
                        }
                        if (valid) quest.Progress[index] = GetWorld().GetMaxFilledSlots(splitType ?? [taskType], slots);
                        continue;
                    }
                    case "countAnimalsObjects":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = GetWorld().CountZooAnimals(taskType);
                        
                        if (value > quest.Progress[index])
                            quest.Progress[index] = value;

                        continue;
                    case "countNumAtThisStreak":
                        var count = GetWorld().CountStreakByItemNames(splitType ?? [taskType]);

                        if (required == 1 && count > 0 && count >= (task.Streak ?? 1))
                            quest.Progress[index] = Math.Max(quest.Progress[index], 1);
                        continue;
                    case "checkStreakEffect":
                        var effect = GetWorld().GetStreakEffectByItemNames(splitType ?? [taskType]);

                        if (effect > 0 && effect >= (task.Streak ?? 1))
                            quest.Progress[index] = Math.Max(quest.Progress[index], 1);
                        continue;
                    case "countFranchiseExpansionsByName":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = CountOpenFranchiseLocations(taskType.Length == 0 ? null : splitType ?? [taskType]);

                        if (value > quest.Progress[index])
                            quest.Progress[index] = value;

                        continue;
                    case "countWorldObjectByClass":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                        {
                            calculatedResults[resultKey] = value = GetWorld().CountBuildingByClassName(taskType);
                        }

                        if (value > quest.Progress[index])
                            quest.Progress[index] = value;

                        continue;
                    case "countHeadquarters":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = GetWorld().CountBuildingByClassName(taskType);
                        
                        if (value > quest.Progress[index])
                            quest.Progress[index] = value;
                        
                        continue;
                    // TODO: Check how to correctly implement sticky quests
                    case "itemGateComplete":
                        if (HasInventoryGateKeys(taskType, task.Gate ?? "build"))
                        {
                            quest.Progress[index] = 1;
                        }

                        continue;
                    case "haveEachCar":
                        if ((splitType ?? [taskType]) is { Length: > 0 } carNames && carNames.All(x => !string.IsNullOrWhiteSpace(x) && GetCarAmount(x) > 0))
                        {
                            quest.Progress[index] = 1;
                        }

                        continue;
                    // TODO: Implement quest extra data
                    case "numberOfCarParts":
                        quest.Progress[index] = Math.Max(quest.Progress[index], (splitType ?? [taskType]).Sum(GetCraftingPartAmount));
                        continue;
                    case "couponObtained":
                        if (HasCoupon(taskType))
                        {
                            quest.Progress[index] = 1;
                        }

                        continue;
                    case "getExpansionByCoord":
                    {
                        // x,y[,worldId]
                        var coords = taskType.Split(',', StringSplitOptions.TrimEntries);
                        if (coords.Length is < 2 or > 3 || !int.TryParse(coords[0], out var x) || !int.TryParse(coords[1], out var y)) continue;
                        if (coords.Length == 3 && coords[2] != GetWorld().Type.ToDescriptionString()) continue;

                        if (GetWorld().IsPointInTerritory(x, y))
                        {
                            quest.Progress[index] = 1;
                        }

                        continue;
                    }
                }
            }
        }
    }

    public List<InventoryItem> CheckCompletedQuests(string? onlyQuest = null)
    {
        var newQuests = new List<Quest>();
        var knownNames = Quests.Select(q => q.Name).ToHashSet(StringComparer.Ordinal);
        var completedNames = Quests.Where(q => q.QuestType == QuestType.Completed)
            .Select(q => q.Name).ToHashSet(StringComparer.Ordinal);
        var consumedItems = new List<InventoryItem>();

        foreach (var item in Quests.Where(x => x.QuestType == QuestType.Active && (onlyQuest == null || x.Name == onlyQuest)).ToList())
        {
            // Older saves can contain duplicate quest rows. Never grant their rewards twice.
            if (completedNames.Contains(item.Name))
            {
                item.QuestType = QuestType.Completed;
                continue;
            }

            if (item.IsCompleted())
            {
                item.QuestType = QuestType.Completed;
                completedNames.Add(item.Name);
                item.ClaimRewards(this);
                consumedItems.AddRange(ConsumeQuestItems(item.Name));

                newQuests.AddRange(item.StartSequels().Where(q => knownNames.Add(q.Name)));
            }
        }

        Quests.AddRange(newQuests);

        foreach (var quest in newQuests)
        {
            var questItem = QuestSettingsManager.Instance.GetItem(quest.Name);

            if (questItem is not null)
                GrantQuestStartItems(questItem);
        }

        return consumedItems;
    }

    // GameQuest::doQuestCompleteConsumptions
    private List<InventoryItem> ConsumeQuestItems(string questName)
    {
        var consumptions = QuestSettingsManager.Instance.GetItem(questName)?.Consumption?.Items ?? [];
        var removed = new List<InventoryItem>();

        foreach (var consumption in consumptions.Where(x => x.Type == "inventory"))
        {
            var owned = CountInventoryItem(consumption.Name);
            var amount = consumption.Number == "all" ? owned :
                int.TryParse(consumption.Number, out var requested) ? Math.Min(requested, owned) : 0;

            if (amount <= 0) continue;

            var removedItem = RemoveItem(consumption.Name, amount);

            if (removedItem is not null)
            {
                removed.Add(removedItem);
            }
        }

        return removed;
    }

    // GameQuestUtility::consumeItemsAtInit
    public List<InventoryItem> ConsumeQuestInitItems()
    {
        var removed = new List<InventoryItem>();
        var completedNames = Quests.Where(q => q.QuestType == QuestType.Completed)
            .Select(q => q.Name).ToHashSet(StringComparer.Ordinal);

        // Ambiguous active rows must never charge the same initial materials twice.
        foreach (var group in Quests.Where(x => x.QuestType == QuestType.Active).GroupBy(q => q.Name, StringComparer.Ordinal))
        {
            if (completedNames.Contains(group.Key) || group.Skip(1).Any()) continue;
            var quest = group.First();
            var tasks = QuestSettingsManager.Instance.GetItem(quest.Name)?.Tasks.Tasks;
            if (tasks is null) continue;
            quest.EnsureTaskCount(tasks.Count);

            for (var index = 0; index < tasks.Count; index++)
            {
                var task = tasks[index];

                if (task.Action != "consumeItemsAtInit" || task.Type is null) continue;
                if (!int.TryParse(task.Total, out var required) || required < 0 ||
                    quest.Progress[index] < 0 || quest.Purchased[index] < 0) continue;

                foreach (var name in task.Type.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct())
                {
                    var remaining = (long)required - quest.Progress[index] - quest.Purchased[index];
                    if (remaining <= 0) break;
                    var owned = (int)Math.Min(CountInventoryItem(name), remaining);
                    if (owned <= 0) continue;

                    quest.Progress[index] += owned;

                    var removedItem = RemoveItem(name, owned);

                    if (removedItem is not null)
                    {
                        removed.Add(removedItem);
                    }
                }
            }
        }

        return removed;
    }

    public void SpawnEligibleQuests()
    {
        if (IsNew) return;

        var worldId = LastPlayedWorldType.ToDescriptionString();
        var population = GetWorld().GetCurrentPopulation();

        foreach (var item in QuestSettingsManager.Instance.GetAllQuests())
        {
            if (item.SpawnsFrom != "noparent") continue;
            if (item.Visible != "true" && !QuestSettingsManager.HiddenSpawnableQuests.Contains(item.Name)) continue;
            if (!string.IsNullOrEmpty(item.Validate)) continue;
            if (item.Experiments is { Count: > 0 }) continue;
            if (item.RequiredLevel is not null && Level < item.RequiredLevel) continue;
            if (item.RequiredPopulation is not null && population < item.RequiredPopulation) continue;

            var worlds = string.IsNullOrEmpty(item.Worlds)
                ? [WorldType.Main.ToDescriptionString()]
                : item.Worlds.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

            if (!worlds.Contains(worldId)) continue;

            StartQuest(item);
        }
    }

    // Called only when the complete quest collection is loaded. Never replay
    // earlier rewards or remove the incorrectly started student quest.
    public bool ResumeGovernorVampireFourth()
    {
        var definition = QuestSettingsManager.Instance.GetItem(GovernorQuestCompatibility.Fourth);
        if (definition is null || definition.SpawnsFrom != GovernorQuestCompatibility.Third ||
            (definition.RequiredLevel is not null && Level < definition.RequiredLevel) ||
            (definition.RequiredPopulation is not null && GetWorld().Population < definition.RequiredPopulation))
            return false;
        if (!new[] { "q_governor_run_act2_vampire_1", "q_governor_run_act2_vampire_2", GovernorQuestCompatibility.Third }
            .All(name => Quests.Any(q => q.Name == name && q.QuestType == QuestType.Completed)))
            return false;
        return StartQuest(definition);
    }

    public bool StartQuest(QuestItem questItem)
    {
        if (Quests.Any(q => q.Name == questItem.Name)) return false;

        Quests.Add(Quest.Create(questItem.Name, questItem.Tasks.Tasks.Count, QuestType.Active));
        GrantQuestStartItems(questItem);

        return true;
    }

    public void GrantQuestStartItems(QuestItem questItem)
    {
        var granted = false;

        if (questItem.Init?.Functions is not null)
        {
            foreach (var function in questItem.Init.Functions.Where(f => f.Name == "grantItemOnInit"))
            {
                granted = true;
                if (function.ItemName == "macro_keys_land_hillside" && questItem.Name == "q_keys_hillside" &&
                    (HasSeenFlag("grantHillside2012") || InventoryItems.Any(i => i.Name == function.ItemName) ||
                     Worlds.Any(w => w.MacroObjects.Any(m => m.ParentItemName == function.ItemName) ||
                         w.Objects.Any(o => o.ItemName is "macro_keys_land_hillside" or "deco_keys_hillside_bg" or
                             "deco_key_hillside_anim" || o.ItemName.StartsWith("res_key_hillside_house", StringComparison.Ordinal)))))
                    continue;
                AddItem(function.ItemName);
            }
        }

        if (!granted && QuestSettingsManager.QuestStartInventoryItem.TryGetValue(questItem.Name, out var items))
        {
            foreach (var item in items)
                AddItem(item);
        }
    }

    public void ExpireQuest(string questName)
    {
        var quest = Quests.FirstOrDefault(x => x.Name == questName && x.QuestType == QuestType.Active);

        if (quest is null) return;

        quest.QuestType = QuestType.Expired;
    }
}
