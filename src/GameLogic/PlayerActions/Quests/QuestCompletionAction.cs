// <copyright file="QuestCompletionAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.Character;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.GameLogic.Views.Quest;
using MUnique.OpenMU.Persistence;

/// <summary>
/// A player action which implements the completion of a quest.
/// </summary>
public class QuestCompletionAction
{
    /// <summary>
    /// Tries to completes the quest of the given group and number for the specified player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="group">The group.</param>
    /// <param name="number">The number.</param>
    public async ValueTask CompleteQuestAsync(Player player, short group, short number)
    {
        using var loggerScope = player.Logger.BeginScope(this.GetType());
        var questState = player.GetQuestState(group, number);
        var activeQuest = questState?.ActiveQuest;
        if (activeQuest is null || activeQuest.IsRetired())
        {
            player.Logger.LogDebug("Failed, no active quest");
            return;
        }

        foreach (var requiredItem in activeQuest.RequiredItems)
        {
            var requiredLevel = requiredItem.DropItemGroup?.ItemLevel;
            var itemCount = player.Inventory?.Items
                .Where(i => Equals(i.Definition, requiredItem.Item)
                            && (requiredLevel is null || requiredLevel == i.Level))
                .Sum(i => i.Pieces());

            if (requiredItem.MinimumNumber <= itemCount)
            {
                continue;
            }

            player.Logger.LogDebug("Failed, required item not found: {0}", requiredItem.Item!.GetNameForLevel(requiredLevel ?? 0));
            return;
        }

        foreach (var requiredKills in activeQuest.RequiredMonsterKills)
        {
            var currentKillCount = questState!.RequirementStates.FirstOrDefault(r => object.Equals(r.Requirement, requiredKills))?.KillCount ?? 0;
            var requiredCount = player.GetRequiredKills(activeQuest, requiredKills);
            if (currentKillCount >= requiredCount)
            {
                continue;
            }

            player.Logger.LogDebug("Failed, required kills of monster {0}: {1}/{2};", requiredKills.Monster?.Designation, currentKillCount, requiredCount);
            return;
        }

        foreach (var requiredEvent in activeQuest.RequiredEvents)
        {
            var completions = questState!.EventStates.FirstOrDefault(s => object.Equals(s.Requirement, requiredEvent))?.Count ?? 0;
            if (completions >= requiredEvent.MinimumNumber)
            {
                continue;
            }

            player.Logger.LogDebug("Failed, required completions of event {0}: {1}/{2};", requiredEvent.EventType, completions, requiredEvent.MinimumNumber);
            return;
        }

        if (activeQuest.RequiresClientAction && !questState!.ClientActionPerformed)
        {
            player.Logger.LogDebug("Failed, client action not performed.");
            return;
        }

        // A money reward which doesn't fit into the inventory would get lost, so the quest stays open until there is room.
        var moneyReward = activeQuest.Rewards.Where(r => r.RewardType == QuestRewardType.Money).Sum(r => (long)r.Value);
        if (moneyReward > 0
            && (long)player.Money + moneyReward > player.GameContext.Configuration.MaximumInventoryMoney)
        {
            player.Logger.LogDebug("Failed, the money reward doesn't fit into the inventory.");
            return;
        }

        // Everything which can fail before the quest is closed must happen before anything is taken or paid:
        // a quest which stays open after its rewards could be handed in again.
        var claimResets = activeQuest.Group is QuestScaling.ChainGroup or QuestScaling.BonusGroup ? player.GetResets() : 0;
        var claimed = player.Account?.QuestClaims?.Any(c => c.Group == activeQuest.Group && c.Number == activeQuest.Number && c.Resets == claimResets) ?? false;
        if (!claimed && player.Account?.QuestClaims is { } claims && activeQuest.Rewards.Any(r => r.OncePerAccount))
        {
            var claim = player.PersistenceContext.CreateNew<AccountQuestClaim>();
            claim.Group = activeQuest.Group;
            claim.Number = activeQuest.Number;
            claim.Resets = claimResets;
            claims.Add(claim);
        }

        questState!.LastFinishedQuest = activeQuest;
        foreach (var requiredItem in activeQuest.RequiredItems)
        {
            var requiredLevel = requiredItem.DropItemGroup?.ItemLevel;
            var items = player.Inventory!.Items
                .Where(item => Equals(item.Definition, requiredItem.Item)
                               && (requiredLevel is null || requiredLevel == item.Level))
                .ToList();

            var remaining = requiredItem.MinimumNumber;
            foreach (var item in items.TakeWhile(_ => remaining > 0))
            {
                var pieces = item.Pieces();
                if (pieces > remaining)
                {
                    item.Durability -= remaining;
                    await player.InvokeViewPlugInAsync<IItemDurabilityChangedPlugIn>(p => p.ItemDurabilityChangedAsync(item, false)).ConfigureAwait(false);
                }
                else
                {
                    await player.DestroyInventoryItemAsync(item).ConfigureAwait(false);
                }

                remaining -= pieces;
            }
        }

        await questState.ClearAsync(player.PersistenceContext).ConfigureAwait(false);
        foreach (var reward in activeQuest.Rewards)
        {
            if (reward.OncePerAccount && claimed)
            {
                player.Logger.LogInformation("Reward {Reward} of quest {Quest} was already paid to this account.", reward.GetId(), activeQuest.GetId());
                continue;
            }

            await AddRewardAsync(player, reward, activeQuest).ConfigureAwait(false);
        }

        await player.InvokeViewPlugInAsync<IQuestCompletionResponsePlugIn>(p => p.QuestCompletedAsync(activeQuest)).ConfigureAwait(false);
        await player.UpdateQuestMarkersAsync().ConfigureAwait(false);
        if (activeQuest.Group != 0)
        {
            await player.ShowBlueMessageAsync($"Quest completed: {activeQuest.Name}").ConfigureAwait(false);
        }
    }

    private static async ValueTask AddLevelsAsync(Player player, int levels)
    {
        var experienceTable = player.GameContext.ExperienceTable;
        for (var i = 0; i < levels; i++)
        {
            var level = (int)player.Attributes![Stats.Level];
            if (level >= player.GameContext.Configuration.MaximumLevel)
            {
                return;
            }

            var missingExperience = experienceTable[level + 1] - player.SelectedCharacter!.Experience;
            await player.AddExperienceAsync(checked((int)Math.Max(1, missingExperience)), null).ConfigureAwait(false);
            if ((int)player.Attributes[Stats.Level] == level)
            {
                // Experience is blocked for this character.
                return;
            }
        }
    }

    private static async ValueTask AddBuffAsync(Player player, QuestReward reward)
    {
        if (reward.BuffReward is not { } effectDefinition || reward.Value <= 0)
        {
            player.Logger.LogError("Buff reward {Reward} has no effect or no duration defined.", reward.GetId());
            return;
        }

        var boosts = effectDefinition.PowerUpDefinitions
            .Where(def => def.Boost is not null && def.TargetAttribute is not null)
            .Select(def => new MagicEffect.ElementWithTarget(player.Attributes!.CreateElement(def), def.TargetAttribute!))
            .ToArray();
        if (boosts.Length == 0)
        {
            player.Logger.LogError("Buff reward {Reward} has an effect without any boost.", reward.GetId());
            return;
        }

        await player.MagicEffectList.AddEffectAsync(new MagicEffect(TimeSpan.FromMinutes(reward.Value), effectDefinition, boosts)).ConfigureAwait(false);
    }

    private static async ValueTask AddRewardAsync(Player player, QuestReward reward, QuestDefinition quest)
    {
        switch (reward.RewardType)
        {
            case QuestRewardType.Attribute:
                var attribute = player.SelectedCharacter!.Attributes.FirstOrDefault(a => object.Equals(a.Definition, reward.AttributeReward));
                if (attribute is null)
                {
                    attribute = player.PersistenceContext.CreateNew<StatAttribute>(reward.AttributeReward, 0);
                    player.SelectedCharacter.Attributes.Add(attribute);
                }

                attribute.Value += reward.Value;

                // Compensate level-up points when doing a quest at a later level.
                if (attribute.Definition == Stats.PointsPerLevelUp)
                {
                    var playerLevel = (int)player.Attributes![Stats.Level];
                    player.SelectedCharacter.LevelUpPoints += (playerLevel - quest.MinimumCharacterLevel) * reward.Value;
                }

                await player.InvokeViewPlugInAsync<ILegacyQuestRewardPlugIn>(p => p.ShowAsync(player, QuestRewardType.Attribute, reward.Value, attribute.Definition)).ConfigureAwait(false);
                break;
            case QuestRewardType.Item:
                var item = player.PersistenceContext.CreateNew<Item>();
                item.AssignValues(reward.ItemReward ?? throw new InvalidOperationException($"Reward {reward.GetId()} is defined as item reward, but has no item assigned"));
                if (await player.Inventory!.AddItemAsync(item).ConfigureAwait(false))
                {
                    await player.InvokeViewPlugInAsync<IItemAppearPlugIn>(p => p.ItemAppearAsync(item)).ConfigureAwait(false);
                }
                else
                {
                    player.CurrentMap?.AddAsync(new DroppedItem(item, player.Position, player.CurrentMap, player, player.GetAsEnumerable()));
                }

                break;
            case QuestRewardType.LevelUpPoints:
                var statPoints = player.GetRewardValue(quest, reward);
                player.SelectedCharacter!.LevelUpPoints += statPoints;
                player.SelectedCharacter.QuestStatPoints += statPoints;

                // The message which tells the client about the points can only carry one byte at once.
                for (var remaining = statPoints; remaining > 0; remaining -= byte.MaxValue)
                {
                    var points = Math.Min(remaining, byte.MaxValue);
                    await player.InvokeViewPlugInAsync<ILegacyQuestRewardPlugIn>(p => p.ShowAsync(player, QuestRewardType.LevelUpPoints, points, null)).ConfigureAwait(false);
                }

                break;
            case QuestRewardType.HonorPoints:
                player.SelectedCharacter!.HonorPoints += reward.Value;
                await player.ShowBlueMessageAsync($"Honour Points: +{reward.Value} (total {player.SelectedCharacter.HonorPoints})").ConfigureAwait(false);
                var honorPoints = player.SelectedCharacter.HonorPoints;
                await player.InvokeViewPlugInAsync<IHonorPointsPlugIn>(p => p.ShowHonorPointsAsync(honorPoints)).ConfigureAwait(false);
                break;
            case QuestRewardType.Levels:
                await AddLevelsAsync(player, reward.Value).ConfigureAwait(false);
                break;
            case QuestRewardType.Buff:
                await AddBuffAsync(player, reward).ConfigureAwait(false);
                break;
            case QuestRewardType.CharacterEvolutionFirstToSecond:
                player.SelectedCharacter!.CharacterClass = player.SelectedCharacter.CharacterClass?.NextGenerationClass
                                                           ?? throw new InvalidOperationException($"Current character class has no next generation");
                await player.ForEachWorldObserverAsync<ILegacyQuestRewardPlugIn>(
                    p => p.ShowAsync(
                        player,
                        QuestRewardType.CharacterEvolutionFirstToSecond,
                        reward.Value,
                        null),
                    true).ConfigureAwait(false);
                break;
            case QuestRewardType.CharacterEvolutionSecondToThird:
                player.SelectedCharacter!.CharacterClass = player.SelectedCharacter.CharacterClass?.NextGenerationClass
                                                           ?? throw new InvalidOperationException($"Current character class has no next generation");
                await player.ForEachWorldObserverAsync<ILegacyQuestRewardPlugIn>(
                    p => p.ShowAsync(
                        player,
                        QuestRewardType.CharacterEvolutionSecondToThird,
                        reward.Value,
                        null),
                    true).ConfigureAwait(false);
                await player.InvokeViewPlugInAsync<IUpdateMasterStatsPlugIn>(p => p.SendMasterStatsAsync()).ConfigureAwait(false);
                break;
            case QuestRewardType.Experience:
                await player.AddExperienceAsync(reward.Value, null).ConfigureAwait(false);
                break;
            case QuestRewardType.ExperienceShare:
                await player.AddExperienceAsync(player.GetRewardValue(quest, reward), null).ConfigureAwait(false);
                break;
            case QuestRewardType.Money:
                player.TryAddMoney(reward.Value);
                await player.InvokeViewPlugInAsync<IUpdateMoneyPlugIn>(p => p.UpdateMoneyAsync()).ConfigureAwait(false);
                break;
            case QuestRewardType.GensAttribution:
                // not yet implemented.
                break;
            case QuestRewardType.Skill:
                if (reward.SkillReward is not { } skill)
                {
                    player.Logger.LogError("Reward has no skill defined.");
                    return;
                }

                if (player.SkillList is not { } skillList)
                {
                    player.Logger.LogError("Can't reward the skill; SkillList is null.");
                    return;
                }

                if (!skillList.ContainsSkill(skill.Number.ToUnsigned()))
                {
                    await skillList.AddLearnedSkillAsync(skill).ConfigureAwait(false);
                }
                else
                {
                    player.Logger.LogWarning($"Skill {skill} is already learned.");
                }

                break;
            default:
                player.Logger.LogWarning("Unknown reward type: {0}", reward.RewardType);
                break;
        }
    }
}