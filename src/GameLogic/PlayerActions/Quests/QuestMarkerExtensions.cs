// <copyright file="QuestMarkerExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using System.Runtime.CompilerServices;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.GameLogic.Views.Quest;

/// <summary>
/// Calculates which quest giving npcs get a marker above their head for a player.
/// </summary>
public static class QuestMarkerExtensions
{
    /// <summary>Marker value: the npc has a quest which the player can start.</summary>
    public const byte Available = 1;

    /// <summary>Marker value: the player can hand in a finished quest at the npc.</summary>
    public const byte ReadyToComplete = 2;

    private static readonly ConditionalWeakTable<Player, string> LastSent = new();

    /// <summary>
    /// Calculates the markers of the player: a finished quest wins over an available one.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The marker of each npc number.</returns>
    public static Dictionary<ushort, byte> GetQuestMarkers(this Player player)
    {
        var result = new Dictionary<ushort, byte>();
        if (player.SelectedCharacter is not { } character)
        {
            return result;
        }

        foreach (var npc in player.GameContext.Configuration.Monsters.Where(m => m.Quests.Count > 0))
        {
            var ready = npc.Quests.Any(quest => Equals(player.GetQuestState(quest.Group)?.ActiveQuest, quest)
                                                && !quest.IsRetired()
                                                && player.IsReadyToComplete(quest));
            if (ready)
            {
                result[(ushort)npc.Number] = ReadyToComplete;
                continue;
            }

            var available = npc.Quests
                .Where(q => q.QualifiedCharacter is null || Equals(q.QualifiedCharacter, character.CharacterClass))
                .Where(player.MeetsRequirementsOf)
                .Where(q => player.GetQuestState(q.Group)?.ActiveQuest is null)
                .Where(q => !player.GetQuestState(q.Group).IsDoneForGood(q))
                .Any(q => player.GetQuestState(q.Group).HasFinishedRequiredQuest(q, player.GetResets()));
            if (available)
            {
                result[(ushort)npc.Number] = Available;
            }
        }

        return result;
    }

    /// <summary>
    /// Sends the markers to the client, but only when they changed since the last time.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="force">If set to <c>true</c>, the markers are sent even when they didn't change.</param>
    /// <returns>The task.</returns>
    public static async ValueTask UpdateQuestMarkersAsync(this Player player, bool force = false)
    {
        try
        {
            var markers = player.GetQuestMarkers();
            var signature = string.Join(',', markers.OrderBy(m => m.Key).Select(m => $"{m.Key}:{m.Value}"));
            if (!force && LastSent.TryGetValue(player, out var last) && last == signature)
            {
                return;
            }

            LastSent.AddOrUpdate(player, signature);
            await player.InvokeViewPlugInAsync<IQuestMarkerPlugIn>(p => p.ShowQuestMarkersAsync(markers)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // A marker is only decoration, it must never break a quest action.
            player.Logger.LogDebug(ex, "Could not update the quest markers.");
        }
    }

    /// <summary>
    /// Gets a value indicating whether the player has fulfilled everything the active quest asks for.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="quest">The quest.</param>
    /// <returns><c>true</c> if the quest can be handed in.</returns>
    public static bool IsReadyToComplete(this Player player, QuestDefinition quest)
    {
        if (player.GetQuestState(quest.Group) is not { } state || !Equals(state.ActiveQuest, quest))
        {
            return false;
        }

        foreach (var requiredItem in quest.RequiredItems)
        {
            var requiredLevel = requiredItem.DropItemGroup?.ItemLevel;
            var itemCount = player.Inventory?.Items
                .Count(i => Equals(i.Definition, requiredItem.Item) && (requiredLevel is null || requiredLevel == i.Level));
            if (requiredItem.MinimumNumber > itemCount)
            {
                return false;
            }
        }

        return quest.RequiredMonsterKills.All(r => (state.RequirementStates.FirstOrDefault(s => Equals(s.Requirement, r))?.KillCount ?? 0) >= player.GetRequiredKills(quest, r))
               && quest.RequiredEvents.All(r => (state.EventStates.FirstOrDefault(s => Equals(s.Requirement, r))?.Count ?? 0) >= r.MinimumNumber)
               && (!quest.RequiresClientAction || state.ClientActionPerformed);
    }
}
