// <copyright file="ChapterCheckerTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Tests;

using MUnique.OpenMU.QuestContent.Checking;
using MUnique.OpenMU.QuestContent.Generation;
using MUnique.OpenMU.QuestContent.Rules;

/// <summary>
/// Tests the checker which stops broken chapters before they reach players.
/// </summary>
[TestFixture]
public class ChapterCheckerTests
{
    /// <summary>
    /// The generated first chapter has no problems.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AcceptsTheGeneratedChapterOneAsync()
    {
        var (catalog, quests) = await CreateAsync().ConfigureAwait(false);

        Assert.That(ChapterChecker.Check(quests, catalog, ChapterRules.Default), Is.Empty);
    }

    /// <summary>
    /// A monster which doesn't spawn anywhere is reported.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ReportsAMonsterThatDoesNotSpawnAnywhereAsync()
    {
        var (catalog, quests) = await CreateAsync().ConfigureAwait(false);
        var broken = Replace(quests, 0, q => q with { Kills = new[] { new KillSpec(9999, 10, "Nowhere") } });

        var problems = ChapterChecker.Check(broken, catalog, ChapterRules.Default);

        Assert.That(problems.Any(p => p.QuestId == quests[0].Id && p.Message.Contains("spawn")), Is.True);
    }

    /// <summary>
    /// A repeated group and number is reported.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ReportsDuplicateGroupAndNumberAsync()
    {
        var (catalog, quests) = await CreateAsync().ConfigureAwait(false);
        var broken = Replace(quests, 1, q => q with { Number = quests[0].Number, Group = quests[0].Group });

        var problems = ChapterChecker.Check(broken, catalog, ChapterRules.Default);

        Assert.That(problems.Any(p => p.Message.Contains("duplicate")), Is.True);
    }

    /// <summary>
    /// More stat points than the budget allows are reported.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ReportsStatPointBudgetOverrunAsync()
    {
        var (catalog, quests) = await CreateAsync().ConfigureAwait(false);
        var broken = Replace(quests, 0, q => q with { Rewards = q.Rewards.Append(new RewardSpec("LevelUpPoints", 300, null, false)).ToList() });

        var problems = ChapterChecker.Check(broken, catalog, ChapterRules.Default);

        Assert.That(problems.Any(p => p.Message.Contains("stat point")), Is.True);
    }

    /// <summary>
    /// The strongest Box of Kundun is not allowed before the twenty-fifth reset.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ReportsFiveBoxBeforeResetTwentyFiveAsync()
    {
        var (catalog, quests) = await CreateAsync().ConfigureAwait(false);
        var broken = Replace(quests, 0, q => q with { Rewards = q.Rewards.Append(new RewardSpec("Item", 1, "BoxOfKundun5", true)).ToList() });

        var problems = ChapterChecker.Check(broken, catalog, ChapterRules.Default);

        Assert.That(problems.Any(p => p.Message.Contains("Kundun")), Is.True);
    }

    /// <summary>
    /// A kill count below the minimum is reported.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ReportsTooFewKillsAsync()
    {
        var (catalog, quests) = await CreateAsync().ConfigureAwait(false);
        var broken = Replace(quests, 0, q => q with { Kills = new[] { q.Kills[0] with { Count = 1 } } });

        var problems = ChapterChecker.Check(broken, catalog, ChapterRules.Default);

        Assert.That(problems.Any(p => p.Message.Contains("kills")), Is.True);
    }

    private static List<QuestSpec> Replace(IReadOnlyList<QuestSpec> quests, int index, Func<QuestSpec, QuestSpec> change)
    {
        var copy = quests.ToList();
        copy[index] = change(copy[index]);
        return copy;
    }

    private static async Task<(Catalog.GameCatalog Catalog, IReadOnlyList<QuestSpec> Quests)> CreateAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        return (catalog, ChapterGenerator.Generate(1, ServerProfile.X5, catalog, ChapterRules.Default));
    }
}
