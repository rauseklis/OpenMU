// <copyright file="ChapterChecker.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Checking;

using MUnique.OpenMU.QuestContent.Catalog;
using MUnique.OpenMU.QuestContent.Generation;
using MUnique.OpenMU.QuestContent.Rules;

/// <summary>
/// A problem which the checker found.
/// </summary>
/// <param name="QuestId">The id of the quest, or an empty text when it concerns the whole chapter.</param>
/// <param name="Message">What is wrong.</param>
public record CheckProblem(string QuestId, string Message);

/// <summary>
/// Checks generated chapters, so that broken content never reaches players.
/// </summary>
public static class ChapterChecker
{
    private static readonly HashSet<string> AllowedItems = new()
    {
        "JewelOfBless", "JewelOfSoul", "JewelOfChaos", "JewelOfLife", "JewelOfCreation", "JewelOfHarmony",
        "BoxOfKundun1", "BoxOfKundun2", "BoxOfKundun3", "BoxOfKundun4", "BoxOfKundun5", "Pet",
    };

    /// <summary>
    /// Checks the quests of one chapter.
    /// </summary>
    /// <param name="quests">The quests.</param>
    /// <param name="catalog">The monsters and maps.</param>
    /// <param name="rules">The rules.</param>
    /// <returns>All problems; empty when the chapter is fine.</returns>
    public static IReadOnlyList<CheckProblem> Check(IReadOnlyList<QuestSpec> quests, GameCatalog catalog, ChapterRules rules)
    {
        var problems = new List<CheckProblem>();
        var spawning = catalog.Spawns.Select(s => s.Monster).ToHashSet();

        foreach (var duplicate in quests.GroupBy(q => q.Id).Where(g => g.Count() > 1))
        {
            problems.Add(new CheckProblem(duplicate.Key, "duplicate id"));
        }

        foreach (var duplicate in quests.GroupBy(q => (q.Group, q.Number)).Where(g => g.Count() > 1))
        {
            problems.Add(new CheckProblem(duplicate.First().Id, $"duplicate group {duplicate.Key.Group} and number {duplicate.Key.Number}"));
        }

        foreach (var quest in quests)
        {
            if (quest.MinLevel < 1 || quest.MaxLevel > 400 || (quest.MaxLevel != 0 && quest.MinLevel > quest.MaxLevel))
            {
                problems.Add(new CheckProblem(quest.Id, $"invalid level window {quest.MinLevel}-{quest.MaxLevel}"));
            }

            foreach (var kill in quest.Kills)
            {
                if (!spawning.Contains(kill.Monster))
                {
                    problems.Add(new CheckProblem(quest.Id, $"monster {kill.Monster} does not spawn on any map"));
                }

                if (kill.Count < rules.MinimumKills)
                {
                    problems.Add(new CheckProblem(quest.Id, $"only {kill.Count} kills, the minimum is {rules.MinimumKills}"));
                }
            }

            foreach (var reward in quest.Rewards)
            {
                CheckReward(quest, reward, problems);
            }

            if (quest.Chain == "gold" && (quest.PartySize != 5 || quest.DistinctClasses != 5))
            {
                problems.Add(new CheckProblem(quest.Id, "the gold quest needs a party of 5 with 5 different classes"));
            }
        }

        var points = quests.SelectMany(q => q.Rewards).Where(r => r.Type == "LevelUpPoints").ToList();
        if (points.Count > rules.MaxStatPointQuests || points.Sum(r => r.Value) > rules.MaxStatPointsPerChapter)
        {
            problems.Add(new CheckProblem(string.Empty, $"stat point budget exceeded: {points.Count} quests, {points.Sum(r => r.Value)} stat points"));
        }

        return problems;
    }

    private static void CheckReward(QuestSpec quest, RewardSpec reward, List<CheckProblem> problems)
    {
        if (reward.Type == "LevelUpPoints" && (reward.Value < 25 || reward.Value > 300))
        {
            problems.Add(new CheckProblem(quest.Id, $"stat points {reward.Value} are outside 25 to 300"));
        }

        if (reward.Type != "Item")
        {
            return;
        }

        if (reward.ItemKey is not { } key || !AllowedItems.Contains(key))
        {
            problems.Add(new CheckProblem(quest.Id, $"item {reward.ItemKey} is not an allowed reward"));
        }
        else if (key == "BoxOfKundun5" && quest.Chapter < 26)
        {
            problems.Add(new CheckProblem(quest.Id, "the +5 Box of Kundun is only allowed after the 25th reset"));
        }

        if (!reward.OncePerAccount)
        {
            problems.Add(new CheckProblem(quest.Id, "item rewards have to be once per account"));
        }
    }
}
