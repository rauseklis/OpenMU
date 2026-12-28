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
    /// Checks the running quests after the player picked up an item: shows how many of a quest item the player has
    /// by now, and announces a quest which is ready.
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
        await player.ShowQuestItemCountsAsync(item).ConfigureAwait(false);
        foreach (var quest in quests)
        {
            await player.AnnounceIfReadyAsync(quest).ConfigureAwait(false);
        }

        await player.UpdateQuestMarkersAsync().ConfigureAwait(false);
    }

    // Like the line for a kill: "[Quest] Collect Item - 1/3".
    private static async ValueTask ShowQuestItemCountsAsync(this Player player, Item item)
    {
        foreach (var quest in player.SelectedCharacter?.QuestStates?.Select(state => state.ActiveQuest).OfType<QuestDefinition>().ToList() ?? [])
        {
            foreach (var required in quest.RequiredItems)
            {
                var level = required.DropItemGroup?.ItemLevel;
                bool IsRequired(Item candidate) => Equals(candidate.Definition, required.Item) && (level is null || level == candidate.Level);
                if (!IsRequired(item))
                {
                    continue;
                }

                var count = player.Inventory?.Items.Where(IsRequired).Sum(i => i.Pieces()) ?? 0;
                if (count > 0 && count <= required.MinimumNumber)
                {
                    var name = quest.Name.GetTranslation(player.Culture);
                    await player.ShowBlueMessageAsync($"[{name}] Collect {required.Item!.GetNameForLevel(level ?? 0)} - {count}/{required.MinimumNumber}").ConfigureAwait(false);
                }
            }
        }
    }
}
