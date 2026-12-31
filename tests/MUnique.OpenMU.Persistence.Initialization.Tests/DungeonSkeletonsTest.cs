// <copyright file="DungeonSkeletonsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.Updates;

/// <summary>
/// Tests the camp of Chief Skeleton Warriors in the Dungeon and the monster names of its quests.
/// </summary>
[TestFixture]
public class DungeonSkeletonsTest
{
    /// <summary>
    /// The camp is added once, and monsters and quests carry the names which the game client shows.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AddsCampAndUsesClientNamesAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var dungeon = configuration.Maps.Single(m => m.Number == 1 && m.Discriminator == 0);

        // A new database has the camp already; take it away to see the update add it to an existing one.
        dungeon.MonsterSpawns.Remove(dungeon.MonsterSpawns.Single(s => s.X1 == 156 && s.Y1 == 40));

        var update = new DungeonSkeletonsUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        var spawn = dungeon.MonsterSpawns.Single(s => s.X1 == 156 && s.Y1 == 40);
        Assert.That(spawn.MonsterDefinition!.Number, Is.EqualTo(16));
        Assert.That(spawn.Quantity, Is.EqualTo(6));

        var terrain = new GameMapTerrain(dungeon);
        var free = 0;
        for (int x = spawn.X1; x <= spawn.X2; x++)
        {
            for (int y = spawn.Y1; y <= spawn.Y2; y++)
            {
                free += terrain.WalkMap[x, y] && !terrain.SafezoneMap[x, y] ? 1 : 0;
            }
        }

        TestContext.Progress.WriteLine($"SKELTILES {free}");
        Assert.That(free, Is.GreaterThanOrEqualTo(6));

        string NameOf(short number) => configuration.Monsters.Single(m => m.Number == number).Designation.ToString()!;
        Assert.That(NameOf(16), Is.EqualTo("Chief Skeleton Warrior"));
        Assert.That(NameOf(8), Is.EqualTo("Poison Bull Fighter"));

        var names = configuration.Monsters.SelectMany(m => m.Quests).Select(q => q.Name.ToString()!).ToList();
        Assert.That(names, Has.Some.Contains("Chief Skeleton Warrior"));
        Assert.That(names, Has.None.Contains("Elite Skeleton"));
        Assert.That(names, Has.None.Contains("Fighter Fighter"));
        Assert.That(names.Where(n => n.StartsWith("Poison Bull", StringComparison.Ordinal)), Is.All.StartsWith("Poison Bull Fighter"));
    }
}
