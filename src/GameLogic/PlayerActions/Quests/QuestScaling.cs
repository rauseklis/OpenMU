// <copyright file="QuestScaling.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The quest master offers a set of quests in each reset. How many monsters a quest asks for and how many stat points
/// it pays follow from its place in the set of the player's reset, so that the same quest grows with every reset.
/// </summary>
public static class QuestScaling
{
    /// <summary>
    /// The quest group of the quests which are done one after the other.
    /// </summary>
    public const short ChainGroup = 100;

    /// <summary>
    /// The quest group of the bonus boss quests, which don't block the chain.
    /// </summary>
    public const short BonusGroup = 101;

    /// <summary>
    /// The quest group of the one quest chain which the quest master offers. Its quests keep their stored numbers, and
    /// its progress stays when the character resets.
    /// </summary>
    public const short StoryChainGroup = 102;

    /// <summary>
    /// The quest group of the event quests of the story, a line of its own beside the chain.
    /// </summary>
    public const short StoryEventGroup = 103;

    /// <summary>
    /// Determines whether the group belongs to the story of the quest master.
    /// </summary>
    /// <param name="group">The quest group.</param>
    /// <returns><c>true</c> for the chain and the event quests.</returns>
    public static bool IsStory(short group) => group is StoryChainGroup or StoryEventGroup;

    /// <summary>
    /// The reset from which on the sets don't change anymore.
    /// </summary>
    private const int MaximumScaledResets = 50;

    private const int FirstKills = 50;
    private const int LastKillsWithoutResets = 5000;
    private const int LastKillsPerReset = 900;
    private const int StatPointsOfAllSets = 5000;

    /// <summary>
    /// Determines whether the quest is offered to a character with this number of resets.
    /// </summary>
    /// <param name="quest">The quest.</param>
    /// <param name="resets">The number of resets.</param>
    /// <returns><c>true</c>, if the number of resets is in the range of the quest.</returns>
    public static bool IsOpenAtReset(this QuestDefinition quest, int resets)
    {
        if (quest.Group is ChainGroup or BonusGroup)
        {
            resets = Math.Min(resets, MaximumScaledResets);
        }

        return quest.MinimumResets <= resets
               && (quest.MaximumResets == default && !quest.LimitedToResets || quest.MaximumResets >= resets);
    }

    /// <summary>
    /// Gets the number of monsters which the player has to kill for this requirement.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="quest">The quest.</param>
    /// <param name="requirement">The requirement of the quest.</param>
    /// <returns>The number of kills.</returns>
    public static int GetRequiredKills(this Player player, QuestDefinition quest, QuestMonsterKillRequirement requirement)
    {
        if (!IsScaled(quest))
        {
            return requirement.MinimumNumber;
        }

        var resets = Math.Min(player.GetResets(), MaximumScaledResets);
        var last = LastKillsWithoutResets + (LastKillsPerReset * resets);
        var (index, count) = GetPlaceInSet(quest, resets);
        if (index < 0 || count < 2)
        {
            // A quest outside of the set of this reset asks for the most, so that it's never a shortcut.
            return last;
        }

        var kills = FirstKills * Math.Pow((double)last / FirstKills, (double)index / (count - 1));
        return (int)Math.Round(kills / 5, MidpointRounding.AwayFromZero) * 5;
    }

    /// <summary>
    /// Gets the value of a reward of the quest for this player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="quest">The quest.</param>
    /// <param name="reward">The reward of the quest.</param>
    /// <returns>The value of the reward.</returns>
    public static int GetRewardValue(this Player player, QuestDefinition quest, QuestReward reward)
    {
        if (reward.RewardType == QuestRewardType.ExperienceShare)
        {
            return player.GetExperienceShare(reward.Value);
        }

        if (reward.RewardType != QuestRewardType.LevelUpPoints)
        {
            return reward.Value;
        }

        var remaining = StatPointsOfAllSets - (player.SelectedCharacter?.QuestStatPoints ?? 0);
        if (IsStory(quest.Group))
        {
            return Math.Clamp(remaining, 0, reward.Value);
        }

        if (!IsScaled(quest))
        {
            return reward.Value;
        }

        var resets = Math.Min(player.GetResets(), MaximumScaledResets);
        var (index, count) = GetPlaceInSet(quest, resets);
        if (index < 0)
        {
            return 0;
        }

        // The sets of all resets share the points; each quest gets its part of the share of its set.
        var ofSet = (StatPointsOfAllSets * (resets + 1) / (MaximumScaledResets + 1)) - (StatPointsOfAllSets * resets / (MaximumScaledResets + 1));
        var ofQuest = (ofSet * (index + 1) / count) - (ofSet * index / count);
        return Math.Clamp(remaining, 0, ofQuest);
    }

    /// <summary>
    /// Gets the number of resets of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The number of resets.</returns>
    public static int GetResets(this Player player) => (int)(player.Attributes?[Stats.Resets] ?? 0);

    // The part of the experience which the current level takes; nothing at the maximum level.
    private static int GetExperienceShare(this Player player, int percent)
    {
        var table = player.GameContext.ExperienceTable;
        var level = (int)(player.Attributes?[Stats.Level] ?? 0);
        if (level < 1 || level + 1 >= table.Length)
        {
            return 0;
        }

        return (int)Math.Min(int.MaxValue, (table[level + 1] - table[level]) * percent / 100);
    }

    private static bool IsScaled(QuestDefinition quest)
        => quest.Group == ChainGroup && quest.QuestGiver?.Number == PlayerQuestExtensions.QuestMasterNpcNumber;

    private static (int Index, int Count) GetPlaceInSet(QuestDefinition quest, int resets)
    {
        var index = -1;
        var count = 0;
        foreach (var other in quest.QuestGiver!.Quests.Where(q => q.Group == ChainGroup && q.IsOpenAtReset(resets)).OrderBy(q => q.Number))
        {
            if (other.Number == quest.Number)
            {
                index = count;
            }

            count++;
        }

        return (index, count);
    }
}
