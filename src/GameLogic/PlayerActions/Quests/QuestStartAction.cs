// <copyright file="QuestStartAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.GameLogic.Views.Quest;

/// <summary>
/// A player action which implements the starting of a quest.
/// </summary>
public class QuestStartAction
{
    private const short LegacyQuestGroup = 0;

    /// <summary>
    /// Tries to start the quest of the given group and number for the specified player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="group">The group.</param>
    /// <param name="number">The number.</param>
    public async ValueTask StartQuestAsync(Player player, short group, short number)
    {
        using var loggerScope = player.Logger.BeginScope(this.GetType());
        var quest = player.GetQuest(group, number);
        if (quest is null)
        {
            player.Logger.LogWarning("Failed, quest not found");
            return;
        }

        if (!player.MeetsRequirementsOf(quest))
        {
            player.Logger.LogDebug("Failed, the level or the resets of the character don't allow quest {Group}/{Number}.", quest.Group, quest.Number);
            return;
        }

        var questState = player.SelectedCharacter!.QuestStates.FirstOrDefault(q => q.Group == group);
        if (questState is null)
        {
            questState = player.PersistenceContext.CreateNew<CharacterQuestState>();
            questState.Group = group;
            player.SelectedCharacter.QuestStates.Add(questState);
        }

        if (questState.ActiveQuest != null)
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

        if (!HasFinishedPreviousStep(player, questState, quest) || !questState.HasFinishedRequiredQuest(quest, player.GetResets()))
        {
            player.Logger.LogWarning("Failed, the previous quest of the chain hasn't been finished: group {Group}, number {Number}.", quest.Group, quest.Number);
            await player.ShowBlueMessageAsync("Finish the quests before this one first.").ConfigureAwait(false);
            return;
        }

        if (quest.RequiredStartMoney > 0)
        {
            if (player.TryRemoveMoney(quest.RequiredStartMoney))
            {
                await player.InvokeViewPlugInAsync<IUpdateMoneyPlugIn>(p => p.UpdateMoneyAsync()).ConfigureAwait(false);
            }
            else
            {
                await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.NotEnoughMoneyToProceed)).ConfigureAwait(false);
                return;
            }
        }

        await questState.ClearAsync(player.PersistenceContext).ConfigureAwait(false);
        questState.ActiveQuest = quest;
        await player.InvokeViewPlugInAsync<IQuestStartedPlugIn>(p => p.QuestStartedAsync(quest)).ConfigureAwait(false);
        await player.UpdateQuestMarkersAsync().ConfigureAwait(false);
        if (quest.Group != LegacyQuestGroup)
        {
            var partyHint = quest.RequiredPartySize > 0 ? $" (needs a party of {quest.RequiredPartySize} nearby)" : string.Empty;
            await player.ShowBlueMessageAsync($"Quest accepted: {quest.Name}{partyHint}").ConfigureAwait(false);
        }
    }

    /// <summary>
    /// The legacy quests which are open to every class build on each other: if the quest before this one
    /// is such a quest too, it has to be finished first. Quests of a specific class are not checked, because
    /// a character which already evolved can't take the ones of the previous class anymore.
    /// </summary>
    private static bool HasFinishedPreviousStep(Player player, CharacterQuestState questState, QuestDefinition quest)
    {
        if (quest.Group != LegacyQuestGroup || quest.QualifiedCharacter is not null)
        {
            return true;
        }

        var hasPreviousStep = player.OpenedNpc?.Definition.Quests
            .Any(q => q.Group == quest.Group && q.Number == quest.Number - 1 && q.QualifiedCharacter is null) ?? false;

        return !hasPreviousStep
               || (questState.LastFinishedQuest is { } lastFinished && lastFinished.Number >= quest.Number - 1);
    }
}