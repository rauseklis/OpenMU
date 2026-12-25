// <copyright file="PlayerQuestExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Configuration.Quests;

/// <summary>
/// Quest related extension methods.
/// </summary>
public static class PlayerQuestExtensions
{
    /// <summary>
    /// The number of quests which the quest list of the game client can hold.
    /// </summary>
    public const int MaximumQuestListLength = 20;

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
        return !IsRetired(quest)
               && quest.MinimumCharacterLevel <= player.Level
               && (quest.MaximumCharacterLevel == default || quest.MaximumCharacterLevel >= player.Level)
               && quest.IsOpenAtReset(player.GetResets());
    }

    /// <summary>
    /// The quest master only offers the story chain. The quests which it had before stay in the data, but aren't
    /// offered anymore.
    /// </summary>
    private static bool IsRetired(QuestDefinition quest)
        => quest.QuestGiver?.Number == QuestMasterNpcNumber
           && quest.Group != QuestScaling.StoryChainGroup;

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
                   .Where(player.IsReadyToComplete)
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
                          .Where(quest => Equals(player.GetQuestState(quest.Group)?.ActiveQuest, quest) && !IsRetired(quest))
                      ?? Enumerable.Empty<QuestDefinition>();
        if (player.UsesSeparateQuestLists())
        {
            // The quest master shows every quest which is still ahead in the order of the chain, also the ones which can't be
            // accepted yet: they have to be done one by one, so only the next one can be started.
            var ahead = player.GetAvailableQuestsOfOpenedNpc()
                .Where(quest => !player.GetQuestState(quest.Group).IsDoneForGood(quest))
                .OrderBy(quest => quest.Group)
                .ThenBy(quest => quest.Number);
            // The board can only select the first quest and a bonus in the second place, so the quest of the chain comes
            // first and the bonus second, whichever of them is running.
            var quests = running.Union(ahead).ToList();
            var chain = quests.Where(quest => quest.Group != QuestScaling.BonusGroup).ToList();
            return chain.Take(1)
                .Concat(quests.Where(quest => quest.Group == QuestScaling.BonusGroup))
                .Concat(chain.Skip(1))
                .Take(MaximumQuestListLength)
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
    /// Gets how many of the item the character can carry. A running quest which asks for more of a limited item than
    /// its limit raises it, otherwise the quest couldn't be finished.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="item">The item definition.</param>
    /// <returns>The number; <c>0</c> means there is no limit.</returns>
    public static int GetStorageLimit(this Player player, ItemDefinition item)
    {
        if (item.StorageLimitPerCharacter == 0)
        {
            return 0;
        }

        var asked = player.SelectedCharacter?.QuestStates?
            .SelectMany(state => state.ActiveQuest?.RequiredItems ?? Enumerable.Empty<QuestItemRequirement>())
            .Where(requirement => Equals(requirement.Item, item))
            .Sum(requirement => requirement.MinimumNumber) ?? 0;
        return Math.Max(item.StorageLimitPerCharacter, asked);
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