// <copyright file="RemoveBloodCastleAngelsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the update which removes the Blood Castle angel test monsters (1119, 1120).
/// </summary>
[TestFixture]
internal class RemoveBloodCastleAngelsTest
{
    /// <summary>
    /// Tests that the monsters, their attributes and their spawns are removed, nothing else, and that running twice is harmless.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RemovesOnlyTheAngelsAndIsRepeatableAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var devias = gameConfiguration.Maps.First(m => m.Number == 2);

        var monstersBefore = gameConfiguration.Monsters.Count;
        var spawnsBefore = gameConfiguration.Maps.Sum(m => m.MonsterSpawns.Count);
        var deviasSpawnsBefore = devias.MonsterSpawns.Count;

        foreach (short number in new short[] { 1119, 1120 })
        {
            var monster = context.CreateNew<MonsterDefinition>();
            gameConfiguration.Monsters.Add(monster);
            monster.Number = number;
            monster.Designation = $"Angel {number}";
            foreach (var definition in gameConfiguration.Monsters.First(m => m.Number != 1119 && m.Attributes.Count >= 3).Attributes.Take(3).Select(a => a.AttributeDefinition).ToList())
            {
                var attribute = context.CreateNew<MonsterAttribute>();
                attribute.AttributeDefinition = definition;
                attribute.Value = 20;
                monster.Attributes.Add(attribute);
            }

            for (byte i = 0; i < 2; i++)
            {
                var area = context.CreateNew<MonsterSpawnArea>();
                area.GameMap = devias;
                area.MonsterDefinition = monster;
                area.Quantity = 1;
                area.X1 = area.X2 = (byte)(235 + i);
                area.Y1 = area.Y2 = 84;
                devias.MonsterSpawns.Add(area);
            }
        }

        Assert.That(gameConfiguration.Monsters.Count, Is.EqualTo(monstersBefore + 2));
        Assert.That(devias.MonsterSpawns.Count, Is.EqualTo(deviasSpawnsBefore + 4));

        var plugIn = new RemoveBloodCastleAngelsPlugIn();
        await plugIn.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);
        await plugIn.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);

        Assert.That(gameConfiguration.Monsters.Any(m => m.Number is 1119 or 1120), Is.False);
        Assert.That(gameConfiguration.Monsters.Count, Is.EqualTo(monstersBefore));
        Assert.That(gameConfiguration.Maps.Sum(m => m.MonsterSpawns.Count), Is.EqualTo(spawnsBefore));
        Assert.That(devias.MonsterSpawns.Count, Is.EqualTo(deviasSpawnsBefore));
        // The monster attributes are removed by the database cascade (as for the removed Fallen Guardians); the in-memory context does not emulate that.
    }

    /// <summary>
    /// Tests that the update does nothing on a database which never had the angels.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DoesNothingWithoutTheAngelsAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var monstersBefore = gameConfiguration.Monsters.Count;
        var spawnsBefore = gameConfiguration.Maps.Sum(m => m.MonsterSpawns.Count);

        await new RemoveBloodCastleAngelsPlugIn().ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);

        Assert.That(gameConfiguration.Monsters.Count, Is.EqualTo(monstersBefore));
        Assert.That(gameConfiguration.Maps.Sum(m => m.MonsterSpawns.Count), Is.EqualTo(spawnsBefore));
    }
}
