// <copyright file="QuestSetGeneratorTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Tests;

using MUnique.OpenMU.QuestContent.Generation;

/// <summary>
/// Tests the quests of all resets.
/// </summary>
[TestFixture]
public class QuestSetGeneratorTests
{
    /// <summary>
    /// 23 blocks of ten quests; the tenth quest of each Kalima is the bonus boss in its own group.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task HasEveryBlockAsync()
    {
        var quests = await GenerateAsync().ConfigureAwait(false);

        Assert.That(quests, Has.Count.EqualTo(230));
        Assert.That(quests.Count(q => q.Group == 101), Is.EqualTo(7));
        Assert.That(quests.Select(q => q.Number), Is.EqualTo(Enumerable.Range(0, 230).Select(i => (3 * i) + 1)));
        Assert.That(quests.Where(q => q.Group == 101).Select(q => q.Map), Is.EqualTo(Enumerable.Range(1, 7).Select(i => $"Kalima {i}")));
    }

    /// <summary>
    /// The number of quests of a set grows as the design says.
    /// </summary>
    /// <param name="resets">The resets.</param>
    /// <param name="expected">The number of quests.</param>
    /// <returns>The task.</returns>
    [TestCase(0, 60)]
    [TestCase(1, 60)]
    [TestCase(2, 70)]
    [TestCase(4, 70)]
    [TestCase(5, 80)]
    [TestCase(7, 90)]
    [TestCase(8, 100)]
    [TestCase(9, 110)]
    [TestCase(10, 120)]
    [TestCase(20, 140)]
    [TestCase(50, 140)]
    public async Task SetSizesMatchTheDesignAsync(int resets, int expected)
    {
        Assert.That(Open(await GenerateAsync().ConfigureAwait(false), resets).Count(), Is.EqualTo(expected));
    }

    /// <summary>
    /// The last quest of a set is on the newest map, never in Kalima.
    /// </summary>
    /// <param name="resets">The resets.</param>
    /// <param name="map">The map of the last quest.</param>
    /// <returns>The task.</returns>
    [TestCase(0, "Tarkan")]
    [TestCase(1, "Tarkan")]
    [TestCase(2, "Icarus")]
    [TestCase(3, "Icarus")]
    [TestCase(4, "Icarus")]
    [TestCase(5, "Aida")]
    [TestCase(6, "Aida")]
    [TestCase(7, "Kanturu")]
    [TestCase(8, "Kanturu Relics")]
    [TestCase(9, "Karutan")]
    [TestCase(10, "Swamp of Calmness")]
    [TestCase(20, "LaCleon")]
    public async Task SetEndsOnTheNewestMapAsync(int resets, string map)
    {
        var last = Open(await GenerateAsync().ConfigureAwait(false), resets).Last(q => q.Group == 100);

        Assert.That(last.Map, Is.EqualTo(map));
    }

    /// <summary>
    /// Monsters which spawn fewer than five times are no targets, except the Kalima boss.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NoRareMonsterIsATargetAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = await GenerateAsync().ConfigureAwait(false);

        foreach (var kill in quests.Where(q => q.Group == 100).SelectMany(q => q.Kills))
        {
            Assert.That(catalog.Spawns.Where(s => s.Monster == kill.Monster).Sum(s => s.Quantity), Is.GreaterThanOrEqualTo(5), kill.MapName);
        }
    }

    /// <summary>
    /// Jewels on the fifth quest, a box on the tenth, levels on the third quest of the first maps, stat points on every chain quest.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RewardsFollowTheTiersAsync()
    {
        var quests = await GenerateAsync().ConfigureAwait(false);
        IReadOnlyList<RewardSpec> Block(int block, int slot) => quests[(block * 10) + slot].Rewards;

        Assert.That(Block(0, 4), Does.Contain(new RewardSpec("Item", 1, "JewelOfBless", true)));
        Assert.That(Block(0, 9), Does.Contain(new RewardSpec("Item", 1, "BoxOfKundun1", true)));
        Assert.That(Block(0, 2), Does.Contain(new RewardSpec("Levels", 10, null, false)));
        Assert.That(Block(4, 9), Does.Contain(new RewardSpec("Item", 1, "BoxOfKundun1", true)));
        Assert.That(Block(22, 9), Does.Contain(new RewardSpec("Item", 1, "BoxOfKundun5", true)));
        Assert.That(Block(0, 0), Does.Contain(new RewardSpec("Money", 100_000, null, false)));
        Assert.That(quests.Where(q => q.Group == 101).SelectMany(q => q.Rewards).Where(r => r.Type == "LevelUpPoints"), Is.Empty);
        Assert.That(quests.Where(q => q.Group == 100).All(q => q.Rewards.Any(r => r.Type == "LevelUpPoints")), Is.True);
        foreach (var resets in new[] { 0, 1, 30 })
        {
            Assert.That(Open(quests, resets).Sum(q => q.Rewards.Where(r => r.Type == "Levels").Sum(r => r.Value)), Is.EqualTo(50), $"reset {resets}");
        }
    }

    /// <summary>
    /// The chain requires the quest before; the first quest and the bonus don't.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task OnlyTheFirstQuestAndTheBonusNeedNoPreviousQuestAsync()
    {
        var quests = await GenerateAsync().ConfigureAwait(false);

        Assert.That(quests.Where(q => !q.RequiresPrevious).Select(q => q.Group).ToList(), Is.EqualTo(new[] { 100, 101, 101, 101, 101, 101, 101, 101 }));
        Assert.That(quests.All(q => q.MinLevel == 20 && q.PartySize == 0), Is.True);
        Assert.That(quests[0].Kills[0].MapName, Is.EqualTo("Devias"));
    }

    private static IEnumerable<QuestSpec> Open(IEnumerable<QuestSpec> quests, int resets)
        => quests.Where(q => q.MinimumResets <= resets && q.MaximumResets >= resets);

    private static async Task<IReadOnlyList<QuestSpec>> GenerateAsync()
        => QuestSetGenerator.Generate(await TestData.GetCatalogAsync().ConfigureAwait(false));
}
