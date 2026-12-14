// <copyright file="ChapterCheckerTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Tests;

using MUnique.OpenMU.QuestContent.Checking;
using MUnique.OpenMU.QuestContent.Generation;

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
    public async Task AcceptsTheGeneratedQuestsAsync()
    {
        var (catalog, quests) = await CreateAsync().ConfigureAwait(false);

        Assert.That(ChapterChecker.Check(quests, catalog), Is.Empty);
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

        var problems = ChapterChecker.Check(broken, catalog);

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

        var problems = ChapterChecker.Check(broken, catalog);

        Assert.That(problems.Any(p => p.Message.Contains("duplicate")), Is.True);
    }

    /// <summary>
    /// A kill count below the minimum is reported.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ReportsTooFewKillsAsync()
    {
        var (catalog, quests) = await CreateAsync().ConfigureAwait(false);
        var broken = Replace(quests, 0, q => q with { Kills = new[] { q.Kills[0] with { Count = 0 } } });

        var problems = ChapterChecker.Check(broken, catalog);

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
        return (catalog, QuestSetGenerator.Generate(catalog));
    }
}
