// <copyright file="ChapterChecker.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Checking;

using MUnique.OpenMU.QuestContent.Catalog;
using MUnique.OpenMU.QuestContent.Generation;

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
        "BoxOfKundun1", "BoxOfKundun2", "BoxOfKundun3", "BoxOfKundun4", "BoxOfKundun5",
    };

    /// <summary>
    /// Checks the quests.
    /// </summary>
    /// <param name="quests">The quests.</param>
    /// <param name="catalog">The monsters and maps.</param>
    /// <returns>All problems; empty when the quests are fine.</returns>
    public static IReadOnlyList<CheckProblem> Check(IReadOnlyList<QuestSpec> quests, GameCatalog catalog)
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

                if (kill.Count < 1)
                {
                    problems.Add(new CheckProblem(quest.Id, $"only {kill.Count} kills, the minimum is 1"));
                }
            }

            foreach (var reward in quest.Rewards)
            {
                CheckReward(quest, reward, problems);
            }
        }

        return problems;
    }

    private static void CheckReward(QuestSpec quest, RewardSpec reward, List<CheckProblem> problems)
    {
        if (reward.Type != "Item")
        {
            return;
        }

        if (reward.ItemKey is not { } key || !AllowedItems.Contains(key))
        {
            problems.Add(new CheckProblem(quest.Id, $"item {reward.ItemKey} is not an allowed reward"));
        }

        if (!reward.OncePerAccount)
        {
            problems.Add(new CheckProblem(quest.Id, "item rewards have to be once per account"));
        }
    }
}
