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
