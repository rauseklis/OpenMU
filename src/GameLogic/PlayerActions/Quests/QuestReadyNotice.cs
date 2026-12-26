// <copyright file="QuestReadyNotice.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.GameLogic.Views;

/// <summary>
/// Tells the player in the middle of the screen that a quest of the story chain can be handed in.
/// The callers ask at the moment a goal is reached, so it shows once.
/// </summary>
public static class QuestReadyNotice
{
    /// <summary>
    /// Shows the message, when the quest is a finished one of the story chain.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="quest">The quest whose goal was just reached.</param>
    public static async ValueTask AnnounceIfReadyAsync(this Player player, QuestDefinition quest)
    {
        if (!QuestScaling.IsStory(quest.Group) || !player.IsReadyToComplete(quest))
        {
            return;
        }

        var message = $"Quest complete: {quest.Name.GetTranslation(player.Culture)}. Return to Roland.";
        await player.InvokeViewPlugInAsync<IShowMessagePlugIn>(p => p.ShowMessageAsync(message, MessageType.GoldenCenter)).ConfigureAwait(false);
    }

    /// <summary>
    /// Checks the running quests after the player picked up an item.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="item">The picked up item.</param>
    public static async ValueTask AnnounceReadyQuestsAsync(this Player player, Item item)
    {
        var quests = player.SelectedCharacter?.QuestStates?
                         .Select(state => state.ActiveQuest)
                         .OfType<QuestDefinition>()
                         .Where(quest => quest.RequiredItems.Any(r => Equals(r.Item, item.Definition)
                                                                      && r.MinimumNumber == player.Inventory?.Items.Where(i => Equals(i.Definition, r.Item)).Sum(i => i.Pieces())))
                         .ToList()
                     ?? [];
        foreach (var quest in quests)
        {
            await player.AnnounceIfReadyAsync(quest).ConfigureAwait(false);
        }

        await player.UpdateQuestMarkersAsync().ConfigureAwait(false);
    }
}
