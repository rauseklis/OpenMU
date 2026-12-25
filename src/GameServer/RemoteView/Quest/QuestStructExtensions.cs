// <copyright file="QuestStructExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Quest;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Packets;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using QuestReward = MUnique.OpenMU.DataModel.Configuration.Quests.QuestReward;

/// <summary>
/// Extensions for quest message structs.
/// </summary>
public static class QuestStructExtensions
{
    /// <summary>The number of conditions and rewards which fit into the quest window.</summary>
    private const int MaximumEntries = 5;

    /// <summary>
    /// Sends the quest states of the legacy quest system.
    /// </summary>
    /// <param name="questState">State of the quest.</param>
    /// <param name="player">The player.</param>
    internal static async ValueTask SendLegacyQuestStateAsync(this CharacterQuestState? questState, RemotePlayer player)
    {
        var connection = player.Connection;
        if (connection is null)
        {
            return;
        }

        var questCount = 7;
        int Write()
        {
            var size = LegacyQuestStateListRef.GetRequiredSize(questCount);
            var span = connection.Output.GetSpan(size)[..size];
            var message = new LegacyQuestStateListRef(span)
            {
                QuestCount = (byte)questCount,
            };

            if (questState?.LastFinishedQuest != null)
            {
                for (int i = 0; i <= questState.LastFinishedQuest.Number; i++)
                {
                    message[i] = LegacyQuestState.Complete;
                }
            }

            if (questState?.ActiveQuest != null)
            {
                message[questState.ActiveQuest.Number] = LegacyQuestState.Active;
            }

            if (player.SelectedCharacter?.CharacterClass?.GetBaseClass(player.GameContext.Configuration).Number != (byte)CharacterClassNumber.DarkKnight)
            {
                message.SecretOfDarkStoneState = LegacyQuestState.Undefined;
            }

            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }

    /// <summary>
    /// Assigns the <paramref name="questState"/> to this <paramref name="message"/>.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="questState">State of the quest.</param>
    /// <param name="player">The player.</param>
    internal static void AssignActiveQuestData(this QuestStateRef message, CharacterQuestState? questState, RemotePlayer player)
    {
        if (questState?.ActiveQuest is { } activeQuest)
        {
            message.QuestNumber = (ushort)activeQuest.Number;
            message.AssignQuestContent(activeQuest, questState, player);
        }
    }

    /// <summary>
    /// Writes a quest which hasn't been started yet, under its starting number.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="quest">The quest.</param>
    /// <param name="player">The player.</param>
    internal static void AssignQuestPreview(this QuestStateRef message, QuestDefinition quest, RemotePlayer player)
    {
        message.QuestNumber = (ushort)quest.StartingNumber;
        message.AssignQuestContent(quest, null, player);
    }

    private static void AssignQuestContent(this QuestStateRef message, QuestDefinition activeQuest, CharacterQuestState? questState, RemotePlayer player)
    {

        var itemSerializer = player.ItemSerializer;
        if (activeQuest.RequiredItems.Any())
        {
            message.ConditionCount = (byte)activeQuest.RequiredItems.Count;
            int i = 0;
            foreach (var requiredItem in activeQuest.RequiredItems)
            {
                requiredItem.AssignTo(message.GetQuestCondition(i), player);
                i++;
            }
        }
        else if (activeQuest.RequiredMonsterKills.Any())
        {
            message.ConditionCount = (byte)activeQuest.RequiredMonsterKills.Count;
            int i = 0;
            foreach (var requiredKill in activeQuest.RequiredMonsterKills)
            {
                requiredKill.AssignTo(message.GetQuestCondition(i), questState, player.GetRequiredKills(activeQuest, requiredKill));
                i++;
            }
        }
        else
        {
            // no requirement states available
        }

        int r = 0;
        foreach (var reward in activeQuest.Rewards.Where(r => r.RewardType.Convert() != RewardType.None && player.IsPaid(activeQuest, r)))
        {
            reward.AssignTo(message.GetQuestReward(r), itemSerializer, player.GetRewardValue(activeQuest, reward));
            r++;
        }

        message.RewardCount = (byte)r;
    }

    /// <summary>
    /// Assigns the <paramref name="questState"/> to this <paramref name="message"/>.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="questState">State of the quest.</param>
    /// <param name="player">The player.</param>
    internal static void AssignActiveQuestData(this QuestStateExtendedRef message, CharacterQuestState? questState, RemotePlayer player)
    {
        if (questState?.ActiveQuest is { } activeQuest)
        {
            message.QuestNumber = (ushort)activeQuest.Number;
            message.AssignQuestContent(activeQuest, questState, player);
        }
    }

    /// <summary>
    /// Writes a quest which hasn't been started yet, under its starting number.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="quest">The quest.</param>
    /// <param name="player">The player.</param>
    internal static void AssignQuestPreview(this QuestStateExtendedRef message, QuestDefinition quest, RemotePlayer player)
    {
        message.QuestNumber = (ushort)quest.StartingNumber;
        message.AssignQuestContent(quest, null, player);
    }

    // Stat points are shared out in whole numbers, so some quests pay none; those aren't listed as a reward.
    private static bool IsPaid(this RemotePlayer player, QuestDefinition quest, QuestReward reward)
        => reward.RewardType != QuestRewardType.LevelUpPoints || player.GetRewardValue(quest, reward) > 0;

    private static void AssignQuestContent(this QuestStateExtendedRef message, QuestDefinition activeQuest, CharacterQuestState? questState, RemotePlayer player)
    {

        var itemSerializer = player.ItemSerializer;
        var conditions = 0;
        foreach (var requiredItem in activeQuest.RequiredItems.Take(MaximumEntries))
        {
            requiredItem.AssignTo(message.GetQuestConditionExtended(conditions++), player);
        }

        foreach (var requiredKill in activeQuest.RequiredMonsterKills.Take(MaximumEntries - conditions))
        {
            requiredKill.AssignTo(message.GetQuestConditionExtended(conditions++), questState, player.GetRequiredKills(activeQuest, requiredKill));
        }

        foreach (var requiredEvent in activeQuest.RequiredEvents.Take(MaximumEntries - conditions))
        {
            requiredEvent.AssignTo(message.GetQuestConditionExtended(conditions++), questState);
        }

        message.ConditionCount = (byte)conditions;

        var rewards = 0;
        foreach (var reward in activeQuest.Rewards.Where(r => r.RewardType.Convert() != RewardType.None && player.IsPaid(activeQuest, r)).Take(MaximumEntries))
        {
            reward.AssignTo(message.GetQuestRewardExtended(rewards++), itemSerializer, player.GetRewardValue(activeQuest, reward));
        }

        message.RewardCount = (byte)rewards;
    }

    /// <summary>
    /// Writes a value of <see cref="ConditionTypeExtended"/>, which is what the extended quest messages carry.
    /// Their field is declared with the old enum, whose numbers differ.
    /// </summary>
    private static void SetType(this QuestConditionExtendedRef condition, ConditionTypeExtended type)
    {
        condition.Type = (ConditionType)(byte)type;
    }

    private static void AssignTo(this QuestEventRequirement eventRequirement, QuestConditionExtendedRef condition, CharacterQuestState? questState)
    {
        condition.SetType(eventRequirement.EventType switch
        {
            DataModel.Configuration.MiniGameType.BloodCastle => ConditionTypeExtended.WinBloodCastle,
            DataModel.Configuration.MiniGameType.ChaosCastle => ConditionTypeExtended.WinChaosCastle,
            DataModel.Configuration.MiniGameType.DevilSquare => ConditionTypeExtended.WinDevilSquare,
            DataModel.Configuration.MiniGameType.IllusionTemple => ConditionTypeExtended.WinIllusionTemple,
            DataModel.Configuration.MiniGameType.Doppelganger => ConditionTypeExtended.WinDoppelganger,
            DataModel.Configuration.MiniGameType.ImperialGuardian => ConditionTypeExtended.WinImperialGuardian,
            DataModel.Configuration.MiniGameType.Kanturu => ConditionTypeExtended.WinKanturu,
            _ => ConditionTypeExtended.None,
        });
        condition.RequirementId = eventRequirement.EventLevel;
        condition.RequiredCount = (uint)eventRequirement.MinimumNumber;
        condition.CurrentCount = (uint)(questState?.EventStates.FirstOrDefault(s => s.Requirement != null && s.Requirement.Equals(eventRequirement))?.Count ?? 0);
    }

    private static void AssignTo(this QuestItemRequirement itemRequirement, QuestConditionRef condition, RemotePlayer player)
    {
        condition.Type = ConditionType.Item;
        condition.RequiredCount = (uint)itemRequirement.MinimumNumber;
        condition.CurrentCount = (uint)(player.Inventory?.Items.Count(item => Equals(item.Definition, itemRequirement.Item)) ?? 0);
        condition.RequirementId = itemRequirement.Item!.GetItemType();
        var temporaryItem = new TemporaryItem { Definition = itemRequirement.Item };
        temporaryItem.Durability = temporaryItem.GetMaximumDurabilityOfOnePiece();
        player.ItemSerializer.SerializeItem(condition.RequiredItemData, temporaryItem);
    }

    private static void AssignTo(this QuestItemRequirement itemRequirement, QuestConditionExtendedRef condition, RemotePlayer player)
    {
        condition.SetType(ConditionTypeExtended.Item);
        condition.RequiredCount = (uint)itemRequirement.MinimumNumber;
        condition.CurrentCount = (uint)(player.Inventory?.Items.Count(item => Equals(item.Definition, itemRequirement.Item)) ?? 0);
        condition.RequirementId = itemRequirement.Item!.GetItemType();
        var temporaryItem = new TemporaryItem { Definition = itemRequirement.Item };
        temporaryItem.Durability = temporaryItem.GetMaximumDurabilityOfOnePiece();
        player.ItemSerializer.SerializeItem(condition.RequiredItemData, temporaryItem);
    }

    private static void AssignTo(this QuestMonsterKillRequirement killRequirement, QuestConditionRef condition, CharacterQuestState? questState, int requiredCount)
    {
        condition.Type = ConditionType.MonsterKills;
        condition.RequiredCount = (uint)requiredCount;
        condition.RequirementId = (ushort)killRequirement.Monster!.Number;
        condition.CurrentCount = (uint)(questState?.RequirementStates.FirstOrDefault(s => s.Requirement != null && s.Requirement.Equals(killRequirement))?.KillCount ?? 0);
    }

    private static void AssignTo(this QuestMonsterKillRequirement killRequirement, QuestConditionExtendedRef condition, CharacterQuestState? questState, int requiredCount)
    {
        condition.SetType(ConditionTypeExtended.MonsterKills);
        condition.RequiredCount = (uint)requiredCount;
        condition.RequirementId = (ushort)killRequirement.Monster!.Number;
        condition.CurrentCount = (uint)(questState?.RequirementStates.FirstOrDefault(s => s.Requirement != null && s.Requirement.Equals(killRequirement))?.KillCount ?? 0);
    }

    private static void AssignTo(this QuestReward questReward, Network.Packets.ServerToClient.QuestRewardRef rewardStruct, IItemSerializer itemSerializer, int value)
    {
        rewardStruct.Type = questReward.RewardType.Convert();
        rewardStruct.RewardCount = (uint)value;
        if (questReward.RewardType == QuestRewardType.Item && questReward.ItemReward is { } itemReward)
        {
            rewardStruct.RewardId = itemReward.Definition!.GetItemType();
            itemSerializer.SerializeItem(rewardStruct.RewardedItemData, itemReward);
        }
    }

    private static void AssignTo(this QuestReward questReward, Network.Packets.ServerToClient.QuestRewardExtendedRef rewardStruct, IItemSerializer itemSerializer, int value)
    {
        rewardStruct.Type = questReward.RewardType.Convert();
        rewardStruct.RewardCount = (uint)value;
        if (questReward.RewardType == QuestRewardType.Item && questReward.ItemReward is { } itemReward)
        {
            rewardStruct.RewardId = itemReward.Definition!.GetItemType();
            itemSerializer.SerializeItem(rewardStruct.RewardedItemData, itemReward);
        }
        else if (questReward.RewardType == QuestRewardType.Buff && questReward.BuffReward is { } buffReward)
        {
            rewardStruct.RewardId = (ushort)buffReward.Number;
        }
    }

    private static ushort GetItemType(this ItemDefinition item)
    {
        // since the original game server/client supports up to 512 items per group, we have to shift the group by 9 bytes instead of 8.
        return (ushort)((ushort)(item.Group << 9) | (ushort)item.Number);
    }
}