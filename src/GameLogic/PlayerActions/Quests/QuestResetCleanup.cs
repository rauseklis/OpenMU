// <copyright file="QuestResetCleanup.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// Closes the chapter of a character after a reset: running quests which are limited to a range of resets and
/// which the character doesn't meet anymore are removed with their progress, and the quest stat points are gone.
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

        foreach (var state in (character.QuestStates ?? Enumerable.Empty<CharacterQuestState>()).Where(s => s.ActiveQuest is { LimitedToResets: true } quest && !player.MeetsRequirementsOf(quest)).ToList())
        {
            await state.ClearAsync(player.PersistenceContext).ConfigureAwait(false);
        }

        character.QuestStatPoints = 0;
        await player.UpdateQuestMarkersAsync(true).ConfigureAwait(false);
    }
}
