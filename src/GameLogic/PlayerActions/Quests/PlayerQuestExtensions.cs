// <copyright file="PlayerQuestExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// Quest related extension methods.
/// </summary>
public static class PlayerQuestExtensions
{
    /// <summary>
    /// The number of quests which the quest list of the game client can hold: a chapter of the chain and the
    /// share of the events. A list of 61 would be the most the packet can carry.
    /// </summary>
    public const int MaximumQuestListLength = 56;

    /// <summary>
    /// The entries of the quest master's list which are kept for the event quests.
    /// </summary>
    public const int EventQuestListShare = 6;

    /// <summary>
    /// The number of Roland the Quest Master, the npc which gives the quests of the quest engine.
    /// </summary>
    public const short QuestMasterNpcNumber = 385;

    /// <summary>
    /// Determines whether the level and the number of resets of the player allow the quest.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="quest">The quest.</param>
    /// <returns><c>true</c>, if the level and resets are in the range of the quest.</returns>
    public static bool MeetsRequirementsOf(this Player player, QuestDefinition quest)
    {
        return !quest.IsRetired()
               && quest.MinimumCharacterLevel <= player.Level
               && (quest.MaximumCharacterLevel == default || quest.MaximumCharacterLevel >= player.Level)
               && quest.IsOpenAtReset(player.GetResets());
    }

    /// <summary>
    /// The quest master only offers the story chain. The quests which it had before stay in the data, but aren't
    /// offered anymore, and one which a character still runs can't be continued or handed in.
    /// </summary>
    /// <param name="quest">The quest.</param>
    /// <returns><c>true</c>, if the quest is gone.</returns>
    public static bool IsRetired(this QuestDefinition quest)
        => quest.QuestGiver?.Number == QuestMasterNpcNumber
           && !QuestScaling.IsStory(quest.Group);

    /// <summary>
    /// Determines whether the quest which has to be finished before this one has been finished.
    /// </summary>
    /// <param name="state">The quest state of the group of the quest.</param>
    /// <param name="quest">The quest.</param>
    /// <param name="resets">The resets of the character; quests which aren't open at them are skipped.</param>
    /// <returns><c>true</c>, if the quest doesn't require a previous one, or the previous one is finished.</returns>
    public static bool HasFinishedRequiredQuest(this CharacterQuestState? state, QuestDefinition quest, int resets)
    {
        if (!quest.RequiresPreviousQuest)
        {
            return true;
        }

        if (state?.LastFinishedQuest is not { } lastFinished)
        {
            return false;
        }

        // The quest before this one in the same group, whatever its number is; each quest of a chain has
        // its own numbers for the offer, the task and the refusal.
        var previousNumber = quest.QuestGiver?.Quests
            .Where(q => q.Group == quest.Group && q.Number < quest.Number && q.IsOpenAtReset(resets))
            .Where(q => q.QualifiedCharacter is null || quest.QualifiedCharacter is null || Equals(q.QualifiedCharacter, quest.QualifiedCharacter))
            .Select(q => (int)q.Number)
            .DefaultIfEmpty(quest.Number - 1)
            .Max() ?? quest.Number - 1;
        return lastFinished.Number >= previousNumber;
    }

    /// <summary>
    /// Gets a value indicating whether the opened npc keeps its quest lists apart: the quests which can be
    /// accepted are listed under "Accept a quest" and the ones which can be handed in under "Complete a quest".
    /// The other npcs show both in one list.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c> if the lists are separate.</returns>
    public static bool UsesSeparateQuestLists(this Player player)
    {
        return player.OpenedNpc?.Definition.Number == QuestMasterNpcNumber;
    }

    /// <summary>
    /// Gets the quests of the opened npc which the player has finished and can hand in now.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The quests which are ready to be handed in.</returns>
    public static IReadOnlyList<QuestDefinition> GetCompletableQuestsOfOpenedNpc(this Player player)
    {
        return player.OpenedNpc?.Definition.Quests
                   .Where(quest => Equals(player.GetQuestState(quest.Group)?.ActiveQuest, quest))
                   .Where(quest => !quest.IsRetired() && player.IsReadyToComplete(quest))
                   .Take(MaximumQuestListLength)
                   .ToList()
               ?? [];
    }

    /// <summary>
    /// Gets the number under which the quest is sent in a quest list. The quest master's board learns the state of
    /// a quest from it: the starting number for an open quest, one more while it runs and two more when it can be
    /// handed in. Selecting any of these numbers selects the quest.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="quest">The listed quest.</param>
    /// <returns>The number for the list.</returns>
    public static short GetQuestListNumber(this Player player, QuestDefinition quest)
    {
        if (!player.UsesSeparateQuestLists() || !Equals(player.GetQuestState(quest.Group)?.ActiveQuest, quest))
        {
            return quest.StartingNumber;
        }

        var offset = player.IsReadyToComplete(quest) ? 2 : 1;
        return (short)(quest.StartingNumber + offset);
    }

    /// <summary>
    /// Gets the quest list which the opened NPC shows to the player: the running quests first, then the available ones
    /// which can be started, cut to <see cref="MaximumQuestListLength"/>.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The quest list of the opened NPC.</returns>
    public static IReadOnlyList<QuestDefinition> GetQuestListOfOpenedNpc(this Player player)
    {
        // A running quest stays listed even when the player doesn't meet its requirements anymore, e.g. after a reset.
        var running = player.OpenedNpc?.Definition.Quests
                          .Where(quest => Equals(player.GetQuestState(quest.Group)?.ActiveQuest, quest) && !quest.IsRetired())
                      ?? Enumerable.Empty<QuestDefinition>();
        if (player.UsesSeparateQuestLists())
        {
            // The quest master shows every quest which is still ahead in the order of the chain, also the ones which can't be
            // accepted yet: they have to be done one by one, so only the next one can be started.
            var ahead = player.GetAvailableQuestsOfOpenedNpc()
                .Where(quest => !player.GetQuestState(quest.Group).IsDoneForGood(quest))
                .OrderBy(quest => quest.Group)
                .ThenBy(quest => quest.Number);
            // The board has a tab for the chain and one for the events, and can only select the first quest of each.
            var quests = running.Union(ahead).ToList();
            var chain = quests.Where(quest => quest.Group != QuestScaling.StoryEventGroup)
                .OrderBy(quest => quest.Group).ThenBy(quest => quest.Number).ToList();
            var events = quests.Where(quest => quest.Group == QuestScaling.StoryEventGroup)
                .OrderBy(quest => quest.Number).ToList();

            // Each line gets a share of the list: the next one of each always fits. The events come first, so that a
            // client which can only hold 20 entries still shows both tabs.
            var eventShare = Math.Min(events.Count, EventQuestListShare);
            return events.Take(eventShare)
                .Concat(chain.Take(MaximumQuestListLength - eventShare))
                .ToList();
        }

        var startable = player.GetAvailableQuestsOfOpenedNpc()
            .Where(quest => !player.GetQuestState(quest.Group).IsDoneForGood(quest))
            .Where(quest => player.GetQuestState(quest.Group).HasFinishedRequiredQuest(quest, player.GetResets()));

        return running.Union(startable)
            .Take(MaximumQuestListLength)
            .ToList();
    }

    /// <summary>
    /// Gets the state of the quest.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="group">The group of the quest.</param>
    /// <param name="number">The number of the quest.</param>
    /// <returns>The quest state, if found; Otherwise, <c>null</c>.</returns>
    public static CharacterQuestState? GetQuestState(this Player player, short group, short number)
    {
        return player.SelectedCharacter?.QuestStates.FirstOrDefault(state => state.Group == group && (state.ActiveQuest?.Number == number || state.ActiveQuest?.StartingNumber == number));
    }

    /// <summary>
    /// Gets the state of the quest of a group.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="group">The group of the quest.</param>
    /// <returns>The quest state, if found; Otherwise, <c>null</c>.</returns>
    public static CharacterQuestState? GetQuestState(this Player player, short group)
    {
        return player.SelectedCharacter?.QuestStates.FirstOrDefault(state => state.Group == group);
    }

    /// <summary>
    /// Determines whether the character can pick up one more of this item. A running quest which asks for more of a
    /// limited item than its limit raises it, otherwise the quest couldn't be finished. The level counts, because one
    /// item definition can be two quest items, e.g. the Scroll of Emperor and the Ring of Honor.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="item">The item which would be picked up.</param>
    /// <returns><c>true</c>, if there is no limit or it isn't reached.</returns>
    public static bool CanCarryAnother(this Player player, Item item)
    {
        if (item.Definition is not { } definition)
        {
            return false;
        }

        if (definition.StorageLimitPerCharacter == 0)
        {
            return true;
        }

        var asked = player.SelectedCharacter?.QuestStates?
            .SelectMany(state => state.ActiveQuest is { } quest && !quest.IsRetired() ? quest.RequiredItems : Enumerable.Empty<QuestItemRequirement>())
            .Where(requirement => Equals(requirement.Item, definition) && (requirement.DropItemGroup?.ItemLevel is null || requirement.DropItemGroup.ItemLevel == item.Level))
            .Sum(requirement => requirement.MinimumNumber) ?? 0;
        var carried = player.Inventory?.Items.Where(other => other.Definition == definition && (asked == 0 || other.Level == item.Level)).Sum(other => other.Pieces()) ?? 0;
        return carried < Math.Max(definition.StorageLimitPerCharacter, asked);
    }

    /// <summary>
    /// Gets the quest definition for the specified group and number depending on the players character class.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="group">The group.</param>
    /// <param name="number">The number.</param>
    /// <returns>The quest definition for the specified group and number depending on the players character class.</returns>
    public static QuestDefinition? GetQuest(this Player player, short group, short number)
    {
        var possibleQuestsOfGroup = player.OpenedNpc?.Definition.Quests
                .Where(q => q.Group == group)
                .Where(q => q.QualifiedCharacter is null || Equals(q.QualifiedCharacter, player.SelectedCharacter?.CharacterClass))
                .OrderBy(q => q.Number);

        return possibleQuestsOfGroup?.FirstOrDefault(q => q.StartingNumber == number || q.Number == number);
    }

    /// <summary>
    /// Determines whether a quest which can't be repeated is already behind the character. Such quests of a
    /// group are done in the order of their numbers, so every one up to the last finished one is done.
    /// </summary>
    /// <param name="state">The quest state of the group of the quest.</param>
    /// <param name="quest">The quest.</param>
    /// <returns><c>true</c>, if the quest must not be started again.</returns>
    public static bool IsDoneForGood(this CharacterQuestState? state, QuestDefinition quest)
    {
        if (quest.Repeatable || state?.LastFinishedQuest is not { } lastFinished)
        {
            return false;
        }

        return Equals(lastFinished, quest)
            || (!lastFinished.Repeatable && lastFinished.Group == quest.Group && quest.Number <= lastFinished.Number);
    }

    /// <summary>
    /// Gets the available quests of the currently opened NPC depending on the players character class.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The available quests of the currently opened NPC depending on the players character class.</returns>
    public static IEnumerable<QuestDefinition> GetAvailableQuestsOfOpenedNpc(this Player player)
    {
        return player.OpenedNpc?.Definition.Quests
                   .Where(q => q.QualifiedCharacter is null
                               || Equals(q.QualifiedCharacter, player.SelectedCharacter?.CharacterClass))
                   .Where(player.MeetsRequirementsOf)
               ?? Enumerable.Empty<QuestDefinition>();
    }
}