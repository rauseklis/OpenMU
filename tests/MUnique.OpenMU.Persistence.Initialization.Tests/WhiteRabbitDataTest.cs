// <copyright file="WhiteRabbitDataTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the White Rabbit (monster 413) of the White Rabbit invasion.
/// </summary>
[TestFixture]
internal class WhiteRabbitDataTest
{
    private const short WhiteRabbit = 413;

    /// <summary>
    /// Tests that a new database contains the White Rabbit with its drops and no normal spawn of it,
    /// and that the installer has nothing to do.
    /// </summary>
    [Test]
    public async Task NewDatabaseContainsTheWhiteRabbitAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);

        AssertRabbit(configuration);
        Assert.That(configuration.Maps.SelectMany(m => m.MonsterSpawns).Any(s => s.MonsterDefinition?.Number == WhiteRabbit), Is.False);
        Assert.That(await AddWhiteRabbitInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False);
    }

    /// <summary>
    /// Tests that the update adds the White Rabbit to a database which doesn't have it, once.
    /// </summary>
    [Test]
    public async Task UpdateAddsTheWhiteRabbitOnceAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);
        var existing = configuration.Monsters.Single(m => m.Number == WhiteRabbit);
        foreach (var group in existing.DropItemGroups.ToList())
        {
            configuration.DropItemGroups.Remove(group);
        }

        configuration.Monsters.Remove(existing);

        var update = new AddWhiteRabbitUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        AssertRabbit(configuration);
    }

    private static async Task<GameConfiguration> CreateConfigurationAsync(InMemoryPersistenceContextProvider provider)
    {
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }

    private static void AssertRabbit(GameConfiguration configuration)
    {
        var rabbit = configuration.Monsters.Single(m => m.Number == WhiteRabbit);
        Assert.That((string)rabbit.Designation, Is.EqualTo("White Rabbit"));
        Assert.That(rabbit.NumberOfMaximumItemDrops, Is.EqualTo(1));
        Assert.That(DefaultDropGenerator.HasCompleteOwnDropTable(rabbit), Is.True, "Exactly one item per kill.");
        Assert.That(
            rabbit.DropItemGroups.Select(g => (string)g.PossibleItems.Single().Name).OrderBy(n => n),
            Is.EqualTo(new[] { "Cherry Blossom Play-Box", "Jewel of Bless", "Jewel of Chaos", "Jewel of Soul" }));
        Assert.That(rabbit.DropItemGroups.Select(g => g.Chance), Is.All.EqualTo(0.25));
    }
}
