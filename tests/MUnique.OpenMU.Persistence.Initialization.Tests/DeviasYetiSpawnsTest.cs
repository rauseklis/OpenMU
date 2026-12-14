// <copyright file="DeviasYetiSpawnsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests that Devias has standard Yetis, which the quests ask for.
/// </summary>
[TestFixture]
internal class DeviasYetiSpawnsTest
{
    private const short DeviasNumber = 2;
    private const short YetiNumber = 19;
    private const short EliteYetiNumber = 20;

    /// <summary>
    /// A new installation has 100 Yetis and 135 Elite Yetis in Devias.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NewInstallationHasYetisInDeviasAsync()
    {
        var (_, configuration) = await CreateAsync().ConfigureAwait(false);

        AssertYetis(configuration);
    }

    /// <summary>
    /// The update gives an existing database the same Yetis, also when it is applied twice.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UpdateAddsYetisToAnExistingDatabaseOnceAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        var devias = Devias(configuration);
        foreach (var spawn in devias.MonsterSpawns.Where(s => s.MonsterDefinition?.Number == YetiNumber).ToList())
        {
            devias.MonsterSpawns.Remove(spawn);
        }

        var biggest = devias.MonsterSpawns.Where(s => s.MonsterDefinition?.Number == EliteYetiNumber).MaxBy(s => s.Quantity)!;
        biggest.Quantity = 200;
        var update = new DeviasYetiSpawnsUpdatePlugIn();

        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        AssertYetis(configuration);
    }

    private static void AssertYetis(GameConfiguration configuration)
    {
        var spawns = Devias(configuration).MonsterSpawns;
        Assert.That(spawns.Where(s => s.MonsterDefinition?.Number == YetiNumber).Sum(s => (int)s.Quantity), Is.EqualTo(100));
        Assert.That(spawns.Where(s => s.MonsterDefinition?.Number == EliteYetiNumber).Sum(s => (int)s.Quantity), Is.EqualTo(135));
    }

    private static GameMapDefinition Devias(GameConfiguration configuration) => configuration.Maps.Single(m => m.Number == DeviasNumber && m.Discriminator == 0);

    private static async Task<(InMemoryPersistenceContextProvider Provider, GameConfiguration Configuration)> CreateAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        return (provider, configuration);
    }
}
