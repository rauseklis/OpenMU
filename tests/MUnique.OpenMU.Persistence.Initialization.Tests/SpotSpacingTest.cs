// <copyright file="SpotSpacingTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the spot spacing update.
/// </summary>
[TestFixture]
public class SpotSpacingTest
{
    /// <summary>
    /// Tests that every move and removal of the list finds its spot.
    /// </summary>
    [Test]
    public async Task EverySpotIsMovedOrRemovedAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();

        // Guard: with an empty list the update would be marked as installed without moving anything.
        Assert.That(SpotSpacingUpdatePlugIn.Moves, Is.Not.Empty);
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        int Count(short map, int x, int y) => configuration.Maps
            .Where(m => m.Number == map && m.Discriminator == 0)
            .SelectMany(m => m.MonsterSpawns)
            .Count(a => a.X2 - a.X1 <= 6 && (a.X1 + a.X2) / 2 == x && (a.Y1 + a.Y2) / 2 == y);

        // Some spots of the live database aren't part of the fresh data (e.g. the Vepar in Atlans), so they're added here.
        var monster = configuration.Monsters.First(m => m.ObjectKind == NpcObjectKind.Monster);
        var wanted = SpotSpacingUpdatePlugIn.Moves.Select(m => (m.Map, X: m.OldX, Y: m.OldY))
            .Concat(SpotSpacingUpdatePlugIn.Removals);
        foreach (var spot in wanted.Where(s => Count(s.Map, s.X, s.Y) == 0))
        {
            var map = configuration.Maps.First(m => m.Number == spot.Map && m.Discriminator == 0);
            var area = context.CreateNew<MonsterSpawnArea>();
            area.GameMap = map;
            area.MonsterDefinition = monster;
            area.Quantity = 1;
            area.SpawnTrigger = SpawnTrigger.Automatic;
            area.X1 = area.X2 = (byte)spot.X;
            area.Y1 = area.Y2 = (byte)spot.Y;
            map.MonsterSpawns.Add(area);
        }

        var before = SpotSpacingUpdatePlugIn.Moves.Select(m => Count(m.Map, m.OldX, m.OldY)).ToList();
        Assert.That(SpotSpacingUpdatePlugIn.Removals.Select(r => Count(r.Map, r.X, r.Y)), Has.All.GreaterThan(0));

        await new SpotSpacingUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var after = SpotSpacingUpdatePlugIn.Moves.Select(m => Count(m.Map, m.NewX, m.NewY)).ToList();
        TestContext.Out.WriteLine($"before {string.Join(",", before)} after {string.Join(",", after)}");
        Assert.That(before, Has.All.GreaterThan(0));
        Assert.That(after, Is.EqualTo(before));
        Assert.That(SpotSpacingUpdatePlugIn.Removals.Select(r => Count(r.Map, r.X, r.Y)), Has.All.EqualTo(0));
    }
}
