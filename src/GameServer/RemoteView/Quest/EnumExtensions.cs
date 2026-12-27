// <copyright file="EnumExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Quest;

using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.Network.Packets.ServerToClient;

/// <summary>
/// Extensions to convert enum values.
/// </summary>
public static class EnumExtensions
{
    /// <summary>
    /// Converts the specified quest reward type.
    /// </summary>
    /// <param name="questRewardType">Type of the quest reward.</param>
    /// <returns>The converted value.</returns>
    public static RewardType Convert(this QuestRewardType questRewardType)
    {
        return questRewardType switch
        {
            QuestRewardType.Item => RewardType.Item,
            QuestRewardType.Experience => RewardType.Experience,
            QuestRewardType.ExperienceShare => RewardType.Experience,
            QuestRewardType.Money => RewardType.Money,
            QuestRewardType.GensAttribution => RewardType.GensContribution,
            QuestRewardType.Buff => RewardType.Buff,
            QuestRewardType.LevelUpPoints => RewardType.LevelUpPoints,
            QuestRewardType.Levels => RewardType.Levels,
            QuestRewardType.HonorPoints => RewardType.HonorPoints,
            _ => RewardType.None, // the quest window can't show the others, e.g. skills or class changes.
        };
    }
}