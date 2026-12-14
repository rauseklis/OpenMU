// <copyright file="QuestResetCleanup.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// Starts the quests of a character anew after a reset: the quest master offers a new set, so the progress of the old one
/// is removed. Running quests which are limited to a range of resets and which the character doesn't meet anymore are
/// removed too. The stat points which the quests gave stay.
/// </summary>
public static class QuestResetCleanup
{
    /// <summary>
    /// Applies the cleanup after the resets of the character changed.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The task.</returns>
    public static async ValueTask ApplyAsync(Player player)
    {
        if (player.SelectedCharacter is not { } character)
        {
            return;
        }

        foreach (var state in (character.QuestStates ?? Enumerable.Empty<CharacterQuestState>()).ToList())
        {
            if (state.Group is QuestScaling.ChainGroup or QuestScaling.BonusGroup)
            {
                await state.ClearAsync(player.PersistenceContext).ConfigureAwait(false);
                state.LastFinishedQuest = null;
            }
            else if (state.ActiveQuest is { LimitedToResets: true } quest && !player.MeetsRequirementsOf(quest))
            {
                await state.ClearAsync(player.PersistenceContext).ConfigureAwait(false);
            }
        }

        await player.UpdateQuestMarkersAsync(true).ConfigureAwait(false);
    }
}
