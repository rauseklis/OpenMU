// <copyright file="RemoveDeviasTestSpawnsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the update which removes the test spawns in Devias.
/// </summary>
[TestFixture]
internal class RemoveDeviasTestSpawnsTest
{
    private static readonly short[] TestMonsters = { 1111, 1112, 1113, 1114, 1115, 1116, 1117, 1118 };

    /// <summary>
    /// Tests that a fresh database has no test spawns in Devias but still has the monsters.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FreshDatabaseHasNoDeviasTestSpawnsAsync()
    {
        var (_, gameConfiguration) = await CreateAsync().ConfigureAwait(false);
        var devias = gameConfiguration.Maps.First(m => m.Number == 2);

        Assert.That(devias.MonsterSpawns.Any(s => s.MonsterDefinition is { } m && TestMonsters.Contains(m.Number)), Is.False);
        Assert.That(gameConfiguration.Monsters.Any(m => m.Number == 1111), Is.True, "the monsters stay: the invasions use them");
    }

    /// <summary>
    /// Tests that only the test spawns in Devias are removed and running twice is harmless.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RemovesOnlyTheDeviasTestSpawnsAndIsRepeatableAsync()
    {
        var (context, gameConfiguration) = await CreateAsync().ConfigureAwait(false);
        var devias = gameConfiguration.Maps.First(m => m.Number == 2);
        var other = gameConfiguration.Maps.First(m => m.Number != 2 && m.MonsterSpawns.Count > 0);
        var deviasBefore = devias.MonsterSpawns.Count;
        var otherBefore = other.MonsterSpawns.Count;

        foreach (var number in TestMonsters)
        {
            var monster = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == number) ?? AddMonster(context, gameConfiguration, number);
            AddSpawn(context, devias, monster, 220);
            AddSpawn(context, other, monster, 100);
        }

        var plugIn = new RemoveDeviasTestSpawnsPlugIn();
        await plugIn.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);
        await plugIn.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);

        Assert.That(devias.MonsterSpawns.Count, Is.EqualTo(deviasBefore), "Devias is back to its normal spawns");
        Assert.That(other.MonsterSpawns.Count, Is.EqualTo(otherBefore + TestMonsters.Length), "spawns on other maps are untouched");
        Assert.That(TestMonsters.All(n => gameConfiguration.Monsters.Any(m => m.Number == n)), Is.True, "no monster definition is deleted");
    }

    /// <summary>
    /// Tests that the update does nothing on a database without the test spawns.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DoesNothingWithoutTheSpawnsAsync()
    {
        var (context, gameConfiguration) = await CreateAsync().ConfigureAwait(false);
        var spawnsBefore = gameConfiguration.Maps.Sum(m => m.MonsterSpawns.Count);

        await new RemoveDeviasTestSpawnsPlugIn().ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);

        Assert.That(gameConfiguration.Maps.Sum(m => m.MonsterSpawns.Count), Is.EqualTo(spawnsBefore));
    }

    private static async Task<(IContext Context, GameConfiguration Configuration)> CreateAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);
        var context = contextProvider.CreateNewContext();
        var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        return (context, gameConfiguration);
    }

    private static MonsterDefinition AddMonster(IContext context, GameConfiguration gameConfiguration, short number)
    {
        var monster = context.CreateNew<MonsterDefinition>();
        gameConfiguration.Monsters.Add(monster);
        monster.Number = number;
        monster.Designation = $"Test {number}";
        return monster;
    }

    private static void AddSpawn(IContext context, GameMapDefinition map, MonsterDefinition monster, byte x)
    {
        var area = context.CreateNew<MonsterSpawnArea>();
        area.GameMap = map;
        area.MonsterDefinition = monster;
        area.Quantity = 1;
        area.X1 = area.X2 = x;
        area.Y1 = area.Y2 = 84;
        map.MonsterSpawns.Add(area);
    }
}
