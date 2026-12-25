// <copyright file="OriginalMonsterSpawnsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests that the monster spawns are the ones of the original Season 6 server.
/// </summary>
[TestFixture]
internal class OriginalMonsterSpawnsTest
{
    /// <summary>
    /// A new installation has the original number of monsters on each map, less the ones cleared around our hunting spots.
    /// </summary>
    /// <param name="mapNumber">The map number.</param>
    /// <param name="expected">The expected number of monsters.</param>
    /// <returns>The task.</returns>
    [TestCase(0, 290)]
    [TestCase(1, 233)]
    [TestCase(2, 269)]
    [TestCase(3, 340)]
    [TestCase(4, 319)]
    [TestCase(7, 337)]
    [TestCase(8, 164)]
    [TestCase(10, 80)]
    [TestCase(24, 61)]
    [TestCase(25, 61)]
    [TestCase(26, 61)]
    [TestCase(27, 61)]
    [TestCase(28, 61)]
    [TestCase(29, 67)]
    [TestCase(31, 202)]
    [TestCase(33, 180)]
    [TestCase(34, 174)]
    [TestCase(36, 67)]
    [TestCase(37, 117)]
    [TestCase(38, 43)]
    [TestCase(41, 28)]
    [TestCase(42, 9)]
    [TestCase(51, 213)]
    [TestCase(56, 282)]
    [TestCase(57, 120)]
    [TestCase(63, 265)]
    [TestCase(80, 93)]
    [TestCase(81, 89)]
    public async Task NewInstallationHasTheOriginalMonstersAsync(short mapNumber, int expected)
    {
        var (_, configuration) = await CreateAsync().ConfigureAwait(false);

        var monsters = Map(configuration, mapNumber).MonsterSpawns
            .Where(s => s.SpawnTrigger == SpawnTrigger.Automatic && s.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster && !HuntingSpots.IsSpot(mapNumber, s))
            .Sum(s => (int)s.Quantity);

        Assert.That(monsters, Is.EqualTo(expected));
    }

    /// <summary>
    /// Each Blood Castle has its own original number of monsters.
    /// </summary>
    /// <param name="mapNumber">The map number.</param>
    /// <param name="expected">The expected number of monsters.</param>
    /// <returns>The task.</returns>
    [TestCase(11, 38)]
    [TestCase(12, 37)]
    [TestCase(13, 42)]
    [TestCase(14, 38)]
    [TestCase(15, 36)]
    [TestCase(16, 35)]
    [TestCase(17, 35)]
    [TestCase(52, 95)]
    public async Task NewInstallationHasTheOriginalBloodCastleMonstersAsync(short mapNumber, int expected)
    {
        var (_, configuration) = await CreateAsync().ConfigureAwait(false);

        var monsters = Map(configuration, mapNumber).MonsterSpawns
            .Where(s => s.SpawnTrigger == SpawnTrigger.AutomaticDuringEvent && s.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster)
            .Sum(s => (int)s.Quantity);

        Assert.That(monsters, Is.EqualTo(expected));
    }

    /// <summary>
    /// Devias has the original mix, less the monsters cleared around our hunting spots.
    /// </summary>
    /// <param name="monsterNumber">The monster number.</param>
    /// <param name="expected">The expected number of monsters.</param>
    /// <returns>The task.</returns>
    [TestCase(19, 40)]
    [TestCase(20, 75)]
    [TestCase(21, 30)]
    [TestCase(22, 40)]
    [TestCase(23, 40)]
    [TestCase(24, 33)]
    [TestCase(25, 11)]
    public async Task DeviasHasTheOriginalMixAsync(short monsterNumber, int expected)
    {
        var (_, configuration) = await CreateAsync().ConfigureAwait(false);

        var count = Map(configuration, 2).MonsterSpawns.Where(s => s.MonsterDefinition?.Number == monsterNumber && !HuntingSpots.IsSpot(2, s)).Sum(s => (int)s.Quantity);

        Assert.That(count, Is.EqualTo(expected));
    }

    /// <summary>
    /// The update replaces wrong spawns, keeps our farm spots, NPCs and event spawns, and changes nothing the second time.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UpdateFixesAnExistingDatabaseAndKeepsOurOwnSpawnsAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var noria = Map(configuration, 3);
        var goblin = configuration.Monsters.Single(m => m.Number == 26);
        var spider = configuration.Monsters.Single(m => m.Number == 3);

        noria.MonsterSpawns.Add(Spawn(context, noria, spider, 139, 63, 247, 164, 60));

        noria.MonsterSpawns.Add(Spawn(context, noria, goblin, 128, 0, 251, 128, 155));
        var eventSpawn = Spawn(context, noria, goblin, 10, 10, 20, 20, 7);
        eventSpawn.SpawnTrigger = SpawnTrigger.OnceAtEventStart;
        noria.MonsterSpawns.Add(eventSpawn);

        var devias = Map(configuration, 2);
        var worm = configuration.Monsters.Single(m => m.Number == 24);
        var farmSpot = Spawn(context, devias, worm, 200, 84, 200, 84, 8);
        devias.MonsterSpawns.Add(farmSpot);
        var lostTower = Map(configuration, 4);
        var shadow = configuration.Monsters.Single(m => m.Number == 36);
        foreach (var spawn in lostTower.MonsterSpawns.Where(s => s.MonsterDefinition?.Number == 36 && s.X1 == 193 && s.Y1 == 108).ToList())
        {
            lostTower.MonsterSpawns.Remove(spawn);
        }

        lostTower.MonsterSpawns.Add(Spawn(context, lostTower, shadow, 193, 108, 193, 108, 8));
        var npcsBefore = devias.MonsterSpawns.Count(s => s.MonsterDefinition?.ObjectKind != NpcObjectKind.Monster);

        var update = new OriginalMonsterSpawnsUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        var afterFirst = Snapshot(configuration);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(Automatic(noria, 3), Is.EqualTo(0), "no Spiders in Noria");
            Assert.That(Automatic(noria, 26), Is.EqualTo(30), "Goblins are the original amount");
            Assert.That(noria.MonsterSpawns, Does.Contain(eventSpawn), "event spawns stay");
            Assert.That(devias.MonsterSpawns, Does.Contain(farmSpot), "farm spots stay");
            Assert.That(farmSpot.Quantity, Is.EqualTo(8));
            Assert.That(lostTower.MonsterSpawns.Where(s => s.MonsterDefinition?.Number == 36 && s.X1 == 193 && s.Y1 == 108).Sum(s => (int)s.Quantity), Is.EqualTo(8), "a farm spot on an original tile stays at 8");
            Assert.That(devias.MonsterSpawns.Count(s => s.MonsterDefinition?.ObjectKind != NpcObjectKind.Monster), Is.EqualTo(npcsBefore), "NPCs stay");
            Assert.That(Snapshot(configuration), Is.EqualTo(afterFirst), "a second run changes nothing");
        });
    }

    private static int Automatic(GameMapDefinition map, short monster)
        => map.MonsterSpawns.Where(s => s.SpawnTrigger == SpawnTrigger.Automatic && s.MonsterDefinition?.Number == monster).Sum(s => (int)s.Quantity);

    private static List<string> Snapshot(GameConfiguration configuration)
        => configuration.Maps
            .SelectMany(m => m.MonsterSpawns.Select(s => $"{m.Number}/{m.Discriminator}:{s.MonsterDefinition?.Number}:{s.X1},{s.Y1},{s.X2},{s.Y2}x{s.Quantity}:{s.SpawnTrigger}"))
            .Order()
            .ToList();

    private static MonsterSpawnArea Spawn(IContext context, GameMapDefinition map, MonsterDefinition monster, byte x1, byte y1, byte x2, byte y2, short quantity)
    {
        var area = context.CreateNew<MonsterSpawnArea>();
        area.GameMap = map;
        area.MonsterDefinition = monster;
        area.X1 = x1;
        area.Y1 = y1;
        area.X2 = x2;
        area.Y2 = y2;
        area.Quantity = quantity;
        area.SpawnTrigger = SpawnTrigger.Automatic;
        return area;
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
