// <copyright file="DungeonHellSpidersTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.Updates;

/// <summary>
/// Tests the camp of Hell Spiders in the Dungeon at 112, 22.
/// </summary>
[TestFixture]
public class DungeonHellSpidersTest
{
    /// <summary>
    /// Six Hell Spiders are added once, on tiles they can stand on.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AddsSixHellSpidersOnceAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var dungeon = configuration.Maps.Single(m => m.Number == 1 && m.Discriminator == 0);
        // A new database has the camp already; take it away to see the update add it to an existing one.
        dungeon.MonsterSpawns.Remove(dungeon.MonsterSpawns.Single(s => s.X1 == 109 && s.Y1 == 19));
        var before = dungeon.MonsterSpawns.Count;

        var update = new DungeonHellSpidersUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        Assert.That(dungeon.MonsterSpawns, Has.Count.EqualTo(before + 1));
        var spawn = dungeon.MonsterSpawns.Last();
        Assert.That(spawn.MonsterDefinition!.Designation.ToString(), Is.EqualTo("Hell Spider"));
        Assert.That(spawn.Quantity, Is.EqualTo(6));
        Assert.That((spawn.X1 + spawn.X2) / 2, Is.EqualTo(112));
        Assert.That((spawn.Y1 + spawn.Y2) / 2, Is.EqualTo(22));

        var terrain = new GameMapTerrain(dungeon);
        var free = 0;
        for (int x = spawn.X1; x <= spawn.X2; x++)
        {
            for (int y = spawn.Y1; y <= spawn.Y2; y++)
            {
                free += terrain.WalkMap[x, y] && !terrain.SafezoneMap[x, y] ? 1 : 0;
            }
        }

        TestContext.Progress.WriteLine($"SPIDERTILES {free}");
        Assert.That(free, Is.GreaterThanOrEqualTo(6));
    }
}
