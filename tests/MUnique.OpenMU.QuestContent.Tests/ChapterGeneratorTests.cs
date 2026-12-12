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
    /// A chapter has ten quests on each of the fourteen maps.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ChapterHasTenQuestsOnEveryMapAsync()
    {
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        var maps = quests.GroupBy(q => q.Kills[0].MapName).ToList();
        Assert.That(maps, Has.Count.EqualTo(14));
        Assert.That(maps.Select(m => m.Count()), Has.All.EqualTo(10));
        var counts = Chains.Select(chain => quests.Count(q => q.Chain == chain)).ToArray();
        Assert.That(counts, Is.EqualTo(new[] { 20, 82, 24, 13, 1 }));
        Assert.That(quests.Select(q => q.Id).Distinct().Count(), Is.EqualTo(140));
        Assert.That(quests.Select(q => (q.Group, q.Number)).Distinct().Count(), Is.EqualTo(140));
    }

    /// <summary>
    /// Every class can teleport to Devias at level 20, so the chapter starts there with the Worms.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ChapterStartsInDeviasWithTheWormsAtLevel20Async()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        Assert.That(quests[0].Kills[0].MapName, Is.EqualTo("Devias"));
        Assert.That(catalog.Monsters.Single(m => m.Number == quests[0].Kills[0].Monster).Name, Is.EqualTo("Worm"));
        Assert.That(quests.All(q => q.MinLevel == 20 && q.MaxLevel == 0), Is.True);
    }

    /// <summary>
    /// The starter maps and the castle owners' map have no quests.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StarterMapsAndLandOfTrialsHaveNoQuestsAsync()
    {
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        var maps = quests.SelectMany(q => q.Kills).Select(k => k.MapName).Distinct().ToList();
        Assert.That(maps, Has.None.AnyOf("Lorencia", "Noria", "Elvenland", "Land_of_Trials"));
    }

    /// <summary>
    /// The first maps follow the order the owner gave, starting with Devias; the others follow the strength of their monsters.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task MapsFollowTheOwnersOrderThenStrengthAsync()
    {
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        var maps = quests.Select(q => q.Kills[0].MapName).Distinct().ToList();
        Assert.That(maps, Is.EqualTo(new[]
        {
            "Devias", "Dungeon", "Atlans", "Lost Tower", "Tarkan", "Icarus", "Aida", "Kanturu_I",
            "Swamp Of Calmness", "Karutan 1", "Vulcanus", "Karutan 2", "Kanturu_III", "LaCleon",
        }));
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
        Assert.That(quests.Select(q => q.Number), Is.EqualTo(Enumerable.Range(0, 140).Select(i => (3 * i) + 1)));
        Assert.That(quests[0].RequiresPrevious, Is.False);
        Assert.That(quests.Skip(1).All(q => q.RequiresPrevious), Is.True);
        Assert.That(quests[^1].Chain, Is.EqualTo("gold"));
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
        Assert.That(points.Sum(), Is.EqualTo(800));
        var rewardedMaps = quests.Where(q => q.Rewards.Any(r => r.Type == "LevelUpPoints")).Select(q => q.Kills[0].MapName).Distinct().Count();
        Assert.That(rewardedMaps, Is.GreaterThanOrEqualTo(8));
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
    /// The sequence finishes a map before the next one, and inside a map it goes from the weakest monster up to the strongest.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task EveryMapIsWalkedFromItsWeakestMonsterToItsStrongestAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);

        var names = quests.Select(q => q.Kills[0].MapName).ToList();
        Assert.That(names.Where((name, i) => i == 0 || name != names[i - 1]).Count(), Is.EqualTo(names.Distinct().Count()));
        foreach (var map in quests.GroupBy(q => q.Kills[0].MapName))
        {
            var strengths = map.Select(q => catalog.Monsters.Single(m => m.Number == q.Kills[0].Monster).Strength).ToList();
            Assert.That(strengths, Is.Ordered, map.Key);
            Assert.That(strengths[^1], Is.GreaterThan(strengths[0]), map.Key);
        }

        var devias = quests.Where(q => q.Kills[0].MapName == "Devias").Select(q => q.Kills[0].Monster).Distinct().Count();
        Assert.That(devias, Is.EqualTo(7), "every Devias monster has a quest");
    }

    /// <summary>
    /// Devias follows the owner's example, with the standard Yeti between the Assassin and the Elite Yeti.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DeviasFollowsTheOwnersExampleAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = await GenerateAsync(ServerProfile.X500).ConfigureAwait(false);

        var devias = quests.Take(10)
            .Select(q => string.Join(" + ", q.Kills.Select(k => $"{k.Count} {catalog.Monsters.Single(m => m.Number == k.Monster).Name}")))
            .ToList();
        Assert.That(devias, Is.EqualTo(new[]
        {
            "50 Worm", "75 Worm", "75 Ice Monster", "100 Ice Monster", "75 Hommerd", "75 Assassin",
            "50 Assassin + 50 Yeti", "150 Yeti", "300 Elite Yeti", "50 Ice Queen",
        }));
    }

    /// <summary>
    /// A quest for the same monsters as the one before it asks for clearly more of them.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ARepeatedMonsterNeedsClearlyMoreKillsAsync()
    {
        var quests = await GenerateAsync(ServerProfile.X500).ConfigureAwait(false);

        for (var i = 1; i < quests.Count; i++)
        {
            if (quests[i].Kills.Select(k => k.Monster).SequenceEqual(quests[i - 1].Kills.Select(k => k.Monster)))
            {
                Assert.That(quests[i].Kills[0].Count - quests[i - 1].Kills[0].Count, Is.GreaterThanOrEqualTo(25), quests[i].Id);
            }
        }
    }

    /// <summary>
    /// Every monster of the quest maps is asked for at least once.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task EveryMonsterOfTheQuestMapsHasAQuestAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = await GenerateAsync(ServerProfile.X500).ConfigureAwait(false);

        var maps = quests.SelectMany(q => q.Kills).Select(k => k.MapName).ToHashSet();
        var asked = quests.SelectMany(q => q.Kills).Select(k => k.Monster).ToHashSet();
        var monsters = catalog.Monsters.ToDictionary(m => m.Number);
        var missing = catalog.Spawns
            .Where(s => monsters.TryGetValue(s.Monster, out var m) && m.Level > 0 && m.Health > 0)
            .GroupBy(s => s.Monster)
            .Where(g => !asked.Contains(g.Key) && g.All(s => maps.Contains(s.MapName)))
            .Select(g => monsters[g.Key].Name)
            .ToList();
        Assert.That(missing, Is.Empty);
    }

    /// <summary>
    /// The x5 server asks for twice the kills of the x500 server.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task X5NeedsTwiceTheKillsAsync()
    {
        var x5 = await GenerateAsync(ServerProfile.X5).ConfigureAwait(false);
        var x500 = await GenerateAsync(ServerProfile.X500).ConfigureAwait(false);

        Assert.That(x5.SelectMany(q => q.Kills).Select(k => k.Count), Is.EqualTo(x500.SelectMany(q => q.Kills).Select(k => k.Count * 2)));
    }

    private static async Task<IReadOnlyList<QuestSpec>> GenerateAsync(ServerProfile server)
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        return ChapterGenerator.Generate(1, server, catalog, ChapterRules.Default);
    }
}
