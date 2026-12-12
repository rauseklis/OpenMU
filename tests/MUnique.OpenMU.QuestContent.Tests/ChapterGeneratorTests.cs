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
    /// The whole chapter is one sequence in one quest group, done one quest after the other.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ChapterIsOneSequenceInOneGroupAsync()
    {
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        Assert.That(quests.Select(q => q.Group).Distinct().Single(), Is.EqualTo(100));
        Assert.That(quests.Select(q => q.Number), Is.EqualTo(Enumerable.Range(0, 50).Select(i => (3 * i) + 1)));
        Assert.That(quests[0].RequiresPrevious, Is.False);
        Assert.That(quests.Skip(1).All(q => q.RequiresPrevious), Is.True);
        Assert.That(quests[^1].Chain, Is.EqualTo("gold"));
    }

    /// <summary>
    /// The level of the character doesn't limit a quest; only the order does.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task LevelDoesNotLimitAQuestAsync()
    {
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        Assert.That(quests.All(q => q.MinLevel == 1 && q.MaxLevel == 0), Is.True);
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
    /// The sequence walks through the maps one after the other, and inside a map from the weakest monster up to the strongest.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task EveryMapIsWalkedFromItsWeakestMonsterUpAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        var steps = quests.Where(q => q.Chain != "gold")
            .Select(q => q.Kills[0])
            .Select(k => (k.MapName, Level: catalog.Monsters.Single(m => m.Number == k.Monster).Level))
            .ToList();
        var finishedMaps = new HashSet<string>();
        for (var i = 1; i < steps.Count; i++)
        {
            if (steps[i].MapName != steps[i - 1].MapName)
            {
                Assert.That(finishedMaps.Contains(steps[i].MapName), Is.False, $"{steps[i].MapName} is left and entered again");
                finishedMaps.Add(steps[i - 1].MapName);
            }
            else
            {
                Assert.That(steps[i].Level, Is.GreaterThan(steps[i - 1].Level), $"{steps[i].MapName} goes back to weaker monsters");
            }
        }
    }

    /// <summary>
    /// Devias starts with the Worms, the weakest monsters of the map.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DeviasStartsWithTheWormsAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        var first = quests.First(q => q.Kills[0].MapName == "Devias");
        Assert.That(catalog.Monsters.Single(m => m.Number == first.Kills[0].Monster).Name, Is.EqualTo("Worm"));
    }

    /// <summary>
    /// A map with several quests ends with a stronger monster than it starts with.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task EveryMapWorksUpToStrongerMonstersAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        foreach (var map in quests.Where(q => q.Chain != "gold").GroupBy(q => q.Kills[0].MapName).Where(g => g.Count() > 1))
        {
            var levels = map.Select(q => catalog.Monsters.Single(m => m.Number == q.Kills[0].Monster).Level).ToList();
            Assert.That(levels[^1], Is.GreaterThan(levels[0]), map.Key);
        }
    }

    private static async Task<IReadOnlyList<QuestSpec>> GenerateAsync(ServerProfile server)
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        return ChapterGenerator.Generate(1, server, catalog, ChapterRules.Default);
    }
}
