// <copyright file="HuntingSpotsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the hunting spots: clusters of monsters on top of the original spawns.
/// </summary>
[TestFixture]
internal class HuntingSpotsTest
{
    /// <summary>
    /// A new installation has the hunting spots, as small clusters.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NewInstallationHasSmallClustersAsync()
    {
        var (_, configuration) = await CreateAsync().ConfigureAwait(false);

        var lostTower = Map(configuration, 4);
        Assert.That(
            lostTower.MonsterSpawns.Count(s => s.MonsterDefinition?.Number == 36 && s.X1 == 193 && s.Y1 == 102 && s.X2 == 199 && s.Y2 == 108 && s.Quantity == 7),
            Is.EqualTo(1),
            "the Shadow spot at 196/105");
        Assert.That(
            Map(configuration, 33).MonsterSpawns.Count(s => s.MonsterDefinition?.Number == 308 && s.X1 == 211 && s.Y1 == 30 && s.X2 == 217 && s.Y2 == 36),
            Is.EqualTo(1),
            "the Death Tree spot at 214/33");

        foreach (var map in new short[] { 4, 8, 33, 37, 38, 80, 81 })
        {
            var spots = Map(configuration, map).MonsterSpawns.Where(s => VersionSeasonSix.Maps.HuntingSpots.IsSpot(map, s)).ToList();
            Assert.That(spots, Is.Not.Empty, $"map {map} has spots");
            Assert.That(spots.All(s => s.X2 - s.X1 <= 6 && s.Y2 - s.Y1 <= 6 && s.Quantity is >= 1 and <= 8), Is.True, $"map {map} spots are small clusters");
        }
    }

    /// <summary>
    /// No ordinary single monster stands next to a spot: they are moved away, not removed.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task OrdinaryMonstersAreMovedAwayFromSpotsAsync()
    {
        var (_, configuration) = await CreateAsync().ConfigureAwait(false);

        var tooClose = configuration.Maps
            .Where(map => map.Discriminator == 0)
            .SelectMany(map =>
            {
                var spots = map.MonsterSpawns.Where(s => VersionSeasonSix.Maps.HuntingSpots.IsSpot(map.Number, s)).ToList();
                return map.MonsterSpawns
                    .Where(s => s.SpawnTrigger == SpawnTrigger.Automatic && s.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster && s.X1 == s.X2 && s.Y1 == s.Y2)
                    .Where(s => spots.Any(spot => s.X1 >= spot.X1 - 4 && s.X1 <= spot.X2 + 4 && s.Y1 >= spot.Y1 - 4 && s.Y1 <= spot.Y2 + 4))
                    .Select(s => $"{map.Number}: {s.MonsterDefinition!.Designation} at {s.X1}/{s.Y1}");
            })
            .ToList();

        Assert.That(tooClose, Is.Empty);
    }

    /// <summary>
    /// Every group of monsters has seven of them at most, and every spot monster respawns after ten seconds.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task GroupsAreSevenAndComeBackQuicklyAsync()
    {
        var (_, configuration) = await CreateAsync().ConfigureAwait(false);

        var spawns = configuration.Maps
            .SelectMany(map => map.MonsterSpawns.Select(s => (map.Number, Spawn: s)))
            .Where(s => s.Spawn.SpawnTrigger == SpawnTrigger.Automatic && s.Spawn.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster)
            .ToList();
        var spots = spawns.Where(s => VersionSeasonSix.Maps.HuntingSpots.IsSpot(s.Number, s.Spawn)).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(spots.GroupBy(s => (s.Number, s.Spawn.X1, s.Spawn.Y1)).Where(g => g.Sum(s => (int)s.Spawn.Quantity) != 7 && g.Any(s => s.Spawn.MonsterDefinition!.Number != 59)).Select(g => g.Key), Is.Empty, "spots hold seven, only the two Zaikan spots hold two");
            Assert.That(spawns.Where(s => s.Spawn.Quantity > 7 && s.Spawn.X2 - s.Spawn.X1 <= 12 && s.Spawn.Y2 - s.Spawn.Y1 <= 12), Is.Empty, "no bigger group");
            Assert.That(spots.Where(s => s.Spawn.MonsterDefinition!.Number is not (49 or 59 or (>= 69 and <= 75)) && s.Spawn.MonsterDefinition.RespawnDelay != TimeSpan.FromSeconds(10)), Is.Empty, "ten seconds");
            Assert.That(spots.Where(s => s.Spawn.MonsterDefinition!.Number is >= 69 and <= 75 && s.Spawn.MonsterDefinition.RespawnDelay != TimeSpan.FromSeconds(12)), Is.Empty, "twelve seconds in Icarus");
            Assert.That(spots.Where(s => s.Spawn.MonsterDefinition!.Number is 49 or 59 && s.Spawn.MonsterDefinition.RespawnDelay <= TimeSpan.FromMinutes(1)), Is.Empty, "Hydra and Zaikan stay slow");
        });
    }

    /// <summary>
    /// Each Kalima level has thirteen spots with the monsters of its own level, and nothing else roams there
    /// except Schriker and Kundun.
    /// </summary>
    /// <param name="mapNumber">The map number.</param>
    /// <param name="level">The Kalima level.</param>
    /// <returns>The task.</returns>
    [TestCase(24, 1)]
    [TestCase(25, 2)]
    [TestCase(26, 3)]
    [TestCase(27, 4)]
    [TestCase(28, 5)]
    [TestCase(29, 6)]
    [TestCase(36, 7)]
    public async Task KalimaHasTheSpotsOfItsLevelAsync(short mapNumber, int level)
    {
        var (_, configuration) = await CreateAsync().ConfigureAwait(false);

        var spawns = Map(configuration, mapNumber).MonsterSpawns
            .Where(s => s.SpawnTrigger == SpawnTrigger.Automatic && s.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster)
            .ToList();
        var spots = spawns.Where(s => VersionSeasonSix.Maps.HuntingSpots.IsSpot(mapNumber, s)).ToList();
        var others = spawns.Except(spots).Select(s => s.MonsterDefinition!.Designation.ToString()!).Distinct().ToList();

        Assert.Multiple(() =>
        {
            Assert.That(spawns.All(s => s.MonsterDefinition!.Designation.ToString()!.EndsWith($" {level}", StringComparison.Ordinal)), Is.True, "monsters of this level");
            Assert.That(spots, Has.Count.EqualTo(13));
            Assert.That(spots.GroupBy(s => s.MonsterDefinition!.Number).Select(g => g.Count()), Is.EquivalentTo(new[] { 2, 2, 2, 2, 2, 2, 1 }), "two spots of each kind and one of Schriker");
            Assert.That(Map(configuration, mapNumber).MonsterSpawns.Count(s => s.MonsterDefinition?.Number == 259), Is.EqualTo(1), "Oracle Layla stays");
            Assert.That(others, Is.EquivalentTo(new[] { $"Schriker {level}", $"Illusion of Kundun {level}" }));
        });
    }

    /// <summary>
    /// The update adds missing spots and can run twice.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UpdateAddsMissingSpotsOnceAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        var tarkan = Map(configuration, 8);
        var before = tarkan.MonsterSpawns.Count;
        var spots = tarkan.MonsterSpawns.Where(s => VersionSeasonSix.Maps.HuntingSpots.IsSpot(8, s)).ToList();
        foreach (var spot in spots)
        {
            tarkan.MonsterSpawns.Remove(spot);
        }

        using var context = provider.CreateNewContext();
        var update = new HuntingSpotsUpdatePlugIn();
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.That(tarkan.MonsterSpawns.Count, Is.EqualTo(before));
    }

    /// <summary>
    /// The original spawn update, followed by the hunting spot update as on a server, ends where a new installation does.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task OriginalSpawnsKeepTheSpotsAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        var aida = Map(configuration, 33);
        var before = aida.MonsterSpawns.Count;

        using var context = provider.CreateNewContext();
        await new OriginalMonsterSpawnsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await new HuntingSpotsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.That(aida.MonsterSpawns.Count, Is.EqualTo(before));
    }

    private static GameMapDefinition Map(GameConfiguration configuration, short number) => configuration.Maps.Single(m => m.Number == number && m.Discriminator == 0);

    private static async Task<(InMemoryPersistenceContextProvider Provider, GameConfiguration Configuration)> CreateAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        return (provider, configuration);
    }
}
