// <copyright file="QuestProgressTracker.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.GameLogic.NPC;

/// <summary>
/// Counts kills and completed events for the running quests of players.
/// </summary>
public static class QuestProgressTracker
{
    /// <summary>
    /// Counts a monster kill for the killer. Quests which require a party (<see cref="QuestDefinition.RequiredPartySize"/>)
    /// and quests which share their kills (<see cref="QuestDefinition.SharesKillsWithParty"/>)
    /// count it for every party member who is nearby and alive as well.
    /// </summary>
    /// <param name="killer">The player who killed the monster.</param>
    /// <param name="monster">The definition of the killed monster.</param>
    /// <param name="onProgress">Is called when a requirement of a player advanced.</param>
    public static async ValueTask AddMonsterKillAsync(Player killer, MonsterDefinition monster, Func<Player, QuestDefinition, QuestMonsterKillRequirement, int, ValueTask> onProgress)
    {
        var players = await GetNearbyGroupAsync(killer).ConfigureAwait(false);

        // Quests which need a full party don't count kills of a smaller group; tell the killer why.
        var tooSmallParty = killer.SelectedCharacter?.QuestStates?
            .Select(state => state.ActiveQuest)
            .FirstOrDefault(quest => quest is { RequiredPartySize: > 0 } && quest.RequiredPartySize > players.Count
                                     && quest.RequiredMonsterKills.Any(r => QuestMonsterFamily.Counts(quest, r.Monster, monster)));
        if (tooSmallParty is not null)
        {
            await killer.ShowBlueMessageAsync($"{tooSmallParty.Name}: needs a party of {tooSmallParty.RequiredPartySize} nearby (now {players.Count}). This kill does not count.").ConfigureAwait(false);
        }

        var tooFewClasses = killer.SelectedCharacter?.QuestStates?
            .Select(state => state.ActiveQuest)
            .FirstOrDefault(quest => quest is { RequiredDistinctClasses: > 0 } && quest.RequiredPartySize <= players.Count
                                     && quest.RequiredDistinctClasses > players.CountDistinctBaseClasses()
                                     && quest.RequiredMonsterKills.Any(r => QuestMonsterFamily.Counts(quest, r.Monster, monster)));
        if (tooFewClasses is not null)
        {
            await killer.ShowBlueMessageAsync($"{tooFewClasses.Name}: needs {tooFewClasses.RequiredDistinctClasses} different classes nearby (now {players.CountDistinctBaseClasses()}). This kill does not count.").ConfigureAwait(false);
        }

        foreach (var player in players)
        {
            var questStates = GetCountingQuests(player, players)
                .Where(state => player == killer || state.ActiveQuest!.RequiredPartySize > 0 || state.ActiveQuest.SharesKillsWithParty);
            foreach (var questState in questStates)
            {
                var quest = questState.ActiveQuest!;
                foreach (var requirement in quest.RequiredMonsterKills.Where(r => QuestMonsterFamily.Counts(quest, r.Monster, monster)))
                {
                    int count;
                    lock (questState)
                    {
                        // Party members can kill at the same time, so only one of them may create or raise the count.
                        var state = questState.RequirementStates.FirstOrDefault(s => Equals(s.Requirement, requirement));
                        if (state is null)
                        {
                            state = player.PersistenceContext.CreateNew<QuestMonsterKillRequirementState>();
                            state.Requirement = requirement;
                            questState.RequirementStates.Add(state);
                        }

                        count = ++state.KillCount;
                    }

                    await onProgress(player, quest, requirement, count).ConfigureAwait(false);
                    if (count == player.GetRequiredKills(quest, requirement))
                    {
                        await player.AnnounceIfReadyAsync(quest).ConfigureAwait(false);
                    }
                }
            }

            await player.UpdateQuestMarkersAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Counts a completed event for every player who completed it.
    /// </summary>
    /// <param name="completers">The players who completed the event together.</param>
    /// <param name="eventType">The type of the event.</param>
    /// <param name="eventLevel">The level of the event.</param>
    public static async ValueTask AddEventCompletionAsync(IReadOnlyCollection<Player> completers, MiniGameType eventType, byte eventLevel)
    {
        foreach (var player in completers)
        {
            var group = completers.Where(other => other == player || (player.Party is { } party && other.Party == party)).ToList();
            foreach (var questState in GetCountingQuests(player, group))
            {
                var quest = questState.ActiveQuest!;
                var requirements = quest.RequiredEvents
                    .Where(r => r.EventType == eventType && IsEventLevelMet(quest, r, eventLevel));
                foreach (var requirement in requirements)
                {
                    int count;
                    lock (questState)
                    {
                        var state = questState.EventStates.FirstOrDefault(s => Equals(s.Requirement, requirement));
                        if (state is null)
                        {
                            state = player.PersistenceContext.CreateNew<QuestEventRequirementState>();
                            state.Requirement = requirement;
                            questState.EventStates.Add(state);
                        }

                        count = ++state.Count;
                    }

                    if (count <= requirement.MinimumNumber)
                    {
                        var name = quest.Name.GetTranslation(player.Culture);
                        await player.ShowBlueMessageAsync($"{name}: {requirement.EventType} {count}/{requirement.MinimumNumber}").ConfigureAwait(false);
                    }

                    if (count == requirement.MinimumNumber)
                    {
                        await player.AnnounceIfReadyAsync(quest).ConfigureAwait(false);
                    }
                }
            }

            await player.UpdateQuestMarkersAsync().ConfigureAwait(false);
        }
    }

    // Which level of an event a player enters depends on their own level, so a goal of the story chain also counts the higher ones.
    private static bool IsEventLevelMet(QuestDefinition quest, QuestEventRequirement requirement, byte eventLevel)
        => requirement.EventLevel == 0
           || requirement.EventLevel == eventLevel
           || (QuestScaling.IsStory(quest.Group) && eventLevel > requirement.EventLevel);

    private static List<CharacterQuestState> GetCountingQuests(Player player, IReadOnlyList<Player> group)
    {
        var classes = -1;
        return player.SelectedCharacter?.QuestStates?
                   .Where(state => state.ActiveQuest is { } quest && !quest.IsRetired() && quest.RequiredPartySize <= group.Count
                                   && (quest.RequiredDistinctClasses <= 0 || quest.RequiredDistinctClasses <= (classes = classes < 0 ? group.CountDistinctBaseClasses() : classes)))
                   .ToList()
               ?? [];
    }

    private static async ValueTask<IReadOnlyList<Player>> GetNearbyGroupAsync(Player killer)
    {
        if (killer.Party is not { } party)
        {
            return [killer];
        }

        var members = party.PartyList.OfType<Player>().Where(member => member != killer).ToList();
        var group = new List<Player> { killer };
        using (await killer.ObserverLock.ReaderLockAsync().ConfigureAwait(false))
        {
            group.AddRange(members.Where(member => member.IsAlive && member.CurrentMap == killer.CurrentMap && killer.Observers.Contains(member)));
        }

        return group;
    }
}
