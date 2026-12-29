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
    /// Tests that every move of the list finds its spot.
    /// </summary>
    [Test]
    public async Task EverySpotIsMovedAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        int Count(short map, int x, int y) => configuration.Maps
            .Where(m => m.Number == map && m.Discriminator == 0)
            .SelectMany(m => m.MonsterSpawns)
            .Count(a => a.X2 - a.X1 <= 6 && (a.X1 + a.X2) / 2 == x && (a.Y1 + a.Y2) / 2 == y);
        var before = SpotSpacingUpdatePlugIn.Moves.Select(m => Count(m.Map, m.OldX, m.OldY)).ToList();

        await new SpotSpacingUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var after = SpotSpacingUpdatePlugIn.Moves.Select(m => Count(m.Map, m.NewX, m.NewY)).ToList();
        TestContext.Out.WriteLine($"before {string.Join(",", before)} after {string.Join(",", after)}");
        Assert.That(before, Has.All.GreaterThan(0));
        Assert.That(after, Is.EqualTo(before));
    }
}
