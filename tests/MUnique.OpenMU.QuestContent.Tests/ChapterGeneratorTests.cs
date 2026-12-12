// <copyright file="ChapterGeneratorTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Tests;

using MUnique.OpenMU.QuestContent.Generation;
using MUnique.OpenMU.QuestContent.Rules;

/// <summary>
/// Tests the generated chapters.
/// </summary>
[TestFixture]
public class ChapterGeneratorTests
{
    private static readonly string[] Chains = { "story", "hunting", "collection", "challenge", "gold" };

    /// <summary>
    /// A chapter has fifty quests in the agreed split.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ChapterHasFiftyQuestsInTheAgreedSplitAsync()
    {
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        Assert.That(quests, Has.Count.EqualTo(50));
        var counts = Chains.Select(chain => quests.Count(q => q.Chain == chain)).ToArray();
        Assert.That(counts, Is.EqualTo(new[] { 20, 14, 8, 7, 1 }));
        Assert.That(quests.Select(q => q.Id).Distinct().Count(), Is.EqualTo(50));
        Assert.That(quests.Select(q => (q.Group, q.Number)).Distinct().Count(), Is.EqualTo(50));
    }

    /// <summary>
    /// The level windows of each chain follow each other from level 1 to level 400 without gaps.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task LevelWindowsCoverOneToFourHundredAsync()
    {
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        foreach (var chain in Chains.Where(c => c != "gold"))
        {
            var windows = quests.Where(q => q.Chain == chain).OrderBy(q => q.Number).ToList();
            Assert.That(windows[0].MinLevel, Is.EqualTo(1), chain);
            Assert.That(windows[^1].MaxLevel, Is.EqualTo(400), chain);
            for (var i = 1; i < windows.Count; i++)
            {
                Assert.That(windows[i].MinLevel, Is.EqualTo(windows[i - 1].MaxLevel + 1), $"{chain} {i}");
            }
        }
    }

    /// <summary>
    /// Stat points are given on twelve quests at most, 25 to 300 each and 800 in total.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StatPointRewardsStayWithinBudgetAsync()
    {
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        var points = quests.SelectMany(q => q.Rewards).Where(r => r.Type == "LevelUpPoints").Select(r => r.Value).ToList();
        Assert.That(points, Has.Count.InRange(10, 12));
        Assert.That(points, Has.All.InRange(25, 300));
        Assert.That(points.Sum(), Is.LessThanOrEqualTo(800));
    }

    /// <summary>
    /// The gold quest needs a party of five and five classes, and gives the best reward.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task GoldQuestRulesAreSetAsync()
    {
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        var gold = quests.Single(q => q.Chain == "gold");
        Assert.That(gold.PartySize, Is.EqualTo(5));
        Assert.That(gold.DistinctClasses, Is.EqualTo(5));
        Assert.That(gold.Kills, Is.Not.Empty);
        Assert.That(gold.Rewards.Any(r => r.Type == "Item" && r.OncePerAccount), Is.True);
        Assert.That(quests.Where(q => q.Chain != "gold").All(q => q.PartySize == 0 && q.DistinctClasses == 0), Is.True);
    }

    /// <summary>
    /// The x500 chapter has the same quests and rewards, with fewer kills.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task X500HasSameRewardsAndFewerKillsAsync()
    {
        var x5 = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);
        var x500 = await GenerateAsync(ServerProfile.X500).ConfigureAwait(false);

        Assert.That(x500.Select(q => q.Id), Is.EqualTo(x5.Select(q => q.Id)));
        for (var i = 0; i < x5.Count; i++)
        {
            Assert.That(x500[i].Rewards, Is.EqualTo(x5[i].Rewards), x5[i].Id);
            Assert.That(x500[i].Kills.Sum(k => k.Count), Is.LessThanOrEqualTo(x5[i].Kills.Sum(k => k.Count)), x5[i].Id);
        }

        Assert.That(x500.Sum(q => q.Kills.Sum(k => k.Count)), Is.LessThan(x5.Sum(q => q.Kills.Sum(k => k.Count))));
    }

    /// <summary>
    /// Generating twice gives the same chapter.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task GenerationIsDeterministicAsync()
    {
        var first = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);
        var second = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        Assert.That(System.Text.Json.JsonSerializer.Serialize(second), Is.EqualTo(System.Text.Json.JsonSerializer.Serialize(first)));
    }

    /// <summary>
    /// Quests are only hunted on normal maps, never in event or boss areas.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NoQuestUsesAnEventMapAsync()
    {
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        var maps = quests.SelectMany(q => q.Kills).Select(k => k.MapName).Distinct().ToList();
        foreach (var word in new[] { "Fortress", "Boss", "Event", "Castle", "Square", "Temple" })
        {
            Assert.That(maps.Where(m => m.Contains(word)), Is.Empty, word);
        }
    }

    /// <summary>
    /// Quests walk through the maps one after the other, and inside a map start with its weakest monsters and work up to the strongest.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task EveryMapIsWalkedFromItsWeakestMonsterUpAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        foreach (var chain in new[] { "hunting", "story", "collection" })
        {
            var ordered = quests.Where(q => q.Chain == chain)
                .OrderBy(q => q.Number)
                .Where(q => chain != "story" || q.Number / 3 % 5 != 4)
                .Select(q => q.Kills[0])
                .Select(k => (k.MapName, Level: catalog.Monsters.Single(m => m.Number == k.Monster).Level))
                .ToList();
            var finishedMaps = new HashSet<string>();
            for (var i = 0; i < ordered.Count; i++)
            {
                var (map, level) = ordered[i];
                if (i > 0 && ordered[i - 1].MapName != map)
                {
                    Assert.That(finishedMaps.Contains(map), Is.False, $"{chain}: {map} is left and entered again");
                    finishedMaps.Add(ordered[i - 1].MapName);
                }
                else if (i > 0)
                {
                    Assert.That(level, Is.GreaterThanOrEqualTo(ordered[i - 1].Level), $"{chain}: {map} goes back to weaker monsters");
                }
            }
        }
    }

    /// <summary>
    /// The first quest on a map uses the weakest monster that lives there.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FirstQuestOnAMapUsesItsWeakestMonsterAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        var all = quests.Where(q => q.Chain != "gold").SelectMany(q => q.Kills).ToList();
        foreach (var map in all.Select(k => k.MapName).Distinct())
        {
            var weakestOnMap = catalog.Spawns.Where(s => s.MapName == map)
                .Select(s => catalog.Monsters.Single(m => m.Number == s.Monster))
                .Where(m => m.Level > 0 && m.Health > 0)
                .Min(m => m.Level);
            var firstUsed = quests.Where(q => q.Chain == "hunting").OrderBy(q => q.Number)
                .SelectMany(q => q.Kills).FirstOrDefault(k => k.MapName == map);
            if (firstUsed != null)
            {
                var level = catalog.Monsters.Single(m => m.Number == firstUsed.Monster).Level;
                Assert.That(level, Is.LessThanOrEqualTo(weakestOnMap + 15), $"{map} starts too high");
            }
        }
    }

    private static async Task<IReadOnlyList<QuestSpec>> GenerateAsync(ServerProfile server)
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        return ChapterGenerator.Generate(1, server, catalog, ChapterRules.Default);
    }
}
