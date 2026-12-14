// <copyright file="QuestSelectAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.GameLogic.Views.Quest;

/// <summary>
/// A player action which implements the selecting of a quest in the quest list.
/// </summary>
public class QuestSelectAction
{
    /// <summary>
    /// Tries to select the quest of the given group and number for the specified player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="group">The <see cref="QuestDefinition.Group"/>.</param>
    /// <param name="number">The <see cref="QuestDefinition.StartingNumber"/>.</param>
    public async ValueTask SelectQuestAsync(Player player, short group, short number)
    {
        using var loggerScope = player.Logger.BeginScope(this.GetType());
        var quest = player.GetQuest(group, number);
        if (quest is null)
        {
            player.Logger.LogDebug("Failed, quest not found");
            return;
        }

        var questState = player.SelectedCharacter?.QuestStates.FirstOrDefault(q => q.Group == group);
        if (questState?.ActiveQuest != null)
        {
            player.Logger.LogDebug("There is already an active quest of this group.");
            await player.InvokeViewPlugInAsync<IQuestProgressPlugIn>(p => p.ShowQuestProgressAsync(questState.ActiveQuest, false)).ConfigureAwait(false);
            return;
        }

        if (questState.IsDoneForGood(quest))
        {
            player.Logger.LogDebug("The quest is not repeatable.");
            return;
        }

        if (!player.MeetsRequirementsOf(quest))
        {
            player.Logger.LogDebug("Failed, the character doesn't meet the requirements of quest {Group}/{Number}.", quest.Group, quest.Number);
            return;
        }

        if (!questState.HasFinishedRequiredQuest(quest, player.GetResets()))
        {
            player.Logger.LogDebug("Failed, the quest before quest {Group}/{Number} isn't finished.", quest.Group, quest.Number);
            await player.ShowBlueMessageAsync("Finish the quests before this one first.").ConfigureAwait(false);
            return;
        }

        if (quest.StartingNumber == number && quest.Number != number)
        {
            if (player.UsesSeparateQuestLists())
            {
                await player.InvokeViewPlugInAsync<IQuestProgressPlugIn>(p => p.ShowQuestPreviewAsync(quest)).ConfigureAwait(false);
            }

            await player.InvokeViewPlugInAsync<IQuestStepInfoPlugIn>(p => p.ShowQuestStepInfoAsync(quest.Group, quest.StartingNumber)).ConfigureAwait(false);
        }
    }
}