// <copyright file="QuestMonsterKillCountPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// This plugin increases the monster kill count of the quest state of active quests.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.QuestMonsterKillCountPlugIn_Name), Description = nameof(PlugInResources.QuestMonsterKillCountPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("416C2231-D7FE-414A-9321-26622E262EF5")]
public class QuestMonsterKillCountPlugIn : IAttackableGotKilledPlugIn, ISupportCustomConfiguration<QuestMonsterKillCountPlugInConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc/>
    public QuestMonsterKillCountPlugInConfiguration? Configuration { get; set; }

    /// <summary>
    /// Is called when an <see cref="IAttackable" /> object got killed by another.
    /// </summary>
    /// <param name="killed">The killed <see cref="IAttackable" />.</param>
    /// <param name="killer">The killer.</param>
    public async ValueTask AttackableGotKilledAsync(IAttackable killed, IAttacker? killer)
    {
        var configuration = this.Configuration ??= CreateDefaultConfiguration();

        if (!(killer is Player player && killed is Monster monster)
            || player.SelectedCharacter is null)
        {
            return;
        }

        await QuestProgressTracker.AddMonsterKillAsync(
            player,
            monster.Definition,
            async (member, quest, requirement, count) =>
            {
                var requiredCount = member.GetRequiredKills(quest, requirement);
                if (requiredCount >= count
                    && configuration.Message.GetTranslation(member.Culture) is { Length: > 0 } translation)
                {
                    var message = string.Format(
                        translation,
                        quest.Name.GetTranslation(member.Culture),
                        QuestMonsterFamily.DisplayName(monster.Definition, monster.Definition.Designation.GetTranslation(member.Culture) ?? string.Empty),
                        count,
                        requiredCount);

                    await member.ShowBlueMessageAsync(message).ConfigureAwait(false);
                }
            }).ConfigureAwait(false);
    }

    public object CreateDefaultConfig()
    {
        return CreateDefaultConfiguration();
    }

    private static QuestMonsterKillCountPlugInConfiguration CreateDefaultConfiguration()
    {
        return new QuestMonsterKillCountPlugInConfiguration();
    }
}