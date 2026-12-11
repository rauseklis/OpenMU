// <copyright file="RolandFirstQuestUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Gives Roland the Quest Master his first quest: kill five Elite Yetis in Devias. Safe to run twice.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("A41C7E93-52D8-4B06-8F3A-7D91E0C264B5")]
public class RolandFirstQuestUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Roland's first quest";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Adds the quest 'Frozen Pests' (kill 5 Elite Yetis) to Roland the Quest Master.";

    /// <summary>
    /// The quest group of the quest; the client texts of the quest are stored under this group.
    /// </summary>
    internal const short QuestGroup = 30;

    private const short RolandNumber = 385;

    private const short EliteYetiNumber = 20;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.RolandFirstQuest;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 11, 21, 30, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var roland = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == RolandNumber);
        var yeti = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == EliteYetiNumber);
        if (roland is null || yeti is null || roland.Quests.Any(q => q.Group == QuestGroup))
        {
            return ValueTask.CompletedTask;
        }

        var quest = context.CreateNew<QuestDefinition>();
        quest.Name = "Frozen Pests";
        quest.Group = QuestGroup;
        quest.StartingNumber = 0;
        quest.Number = 1;
        quest.RefuseNumber = 2;
        quest.MinimumCharacterLevel = 1;
        quest.MaximumCharacterLevel = 400;
        quest.Repeatable = false;
        quest.QuestGiver = roland;
        roland.Quests.Add(quest);

        var kills = context.CreateNew<QuestMonsterKillRequirement>();
        kills.Monster = yeti;
        kills.MinimumNumber = 5;
        quest.RequiredMonsterKills.Add(kills);

        AddReward(context, quest, QuestRewardType.Money, 30000);
        AddReward(context, quest, QuestRewardType.Experience, 20000);
        return ValueTask.CompletedTask;
    }

    private static void AddReward(IContext context, QuestDefinition quest, QuestRewardType type, int value)
    {
        var reward = context.CreateNew<QuestReward>();
        reward.RewardType = type;
        reward.Value = value;
        quest.Rewards.Add(reward);
    }
}
