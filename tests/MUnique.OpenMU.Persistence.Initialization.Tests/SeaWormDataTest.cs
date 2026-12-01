// <copyright file="SeaWormDataTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the Sea Worm (monster 50) of the Atlans Sea Worm invasion: its values and its drop table of exactly one item per kill
/// (Pink, Blue Chocolate Box and Box of Luck 3.33% each, Silver Box 1%, Star 20%, fruits 25%, jewels 29.67%, Play-Box 14.34%).
/// </summary>
[TestFixture]
internal class SeaWormDataTest
{
    private const short SeaWorm = 50;

    /// <summary>
    /// Tests that a new database contains the Sea Worm with its values and drops, and no normal spawn of it.
    /// </summary>
    [Test]
    public async Task NewDatabaseContainsTheSeaWormAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);

        var worm = configuration.Monsters.Single(m => m.Number == SeaWorm);
        Assert.That((string)worm.Designation, Is.EqualTo("Sea Worm"));
        Assert.That((worm[Stats.Level], worm[Stats.MaximumHealth], worm[Stats.MinimumPhysBaseDmg], worm[Stats.MaximumPhysBaseDmg], worm[Stats.DefenseBase]), Is.EqualTo((74f, 19000f, 250f, 310f, 200f)));
        Assert.That(configuration.Maps.SelectMany(m => m.MonsterSpawns).Any(s => s.MonsterDefinition?.Number == SeaWorm), Is.False, "Only the invasion spawns it.");
        AssertDrops(worm, configuration);
    }

    /// <summary>
    /// Tests that the update adds the Sea Worm with its drops to a database which doesn't have it, once.
    /// </summary>
    [Test]
    public async Task UpdateAddsTheSeaWormOnceAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);
        var existing = configuration.Monsters.Single(m => m.Number == SeaWorm);
        foreach (var group in existing.DropItemGroups.ToList())
        {
            configuration.DropItemGroups.Remove(group);
        }

        configuration.Monsters.Remove(existing);

        var update = new AddSeaWormUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        var worm = configuration.Monsters.Single(m => m.Number == SeaWorm);
        AssertDrops(worm, configuration);
        Assert.That(update.IsMandatory, Is.True);
    }

    /// <summary>
    /// Tests that the update replaces old drops of an existing Sea Worm (e.g. on the live database) by its drop table.
    /// </summary>
    [Test]
    public async Task UpdateReplacesOldDropsAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);
        var worm = configuration.Monsters.Single(m => m.Number == SeaWorm);
        foreach (var group in worm.DropItemGroups.ToList())
        {
            worm.DropItemGroups.Remove(group);
            configuration.DropItemGroups.Remove(group);
        }

        using (var context = provider.CreateNewContext())
        {
            var old = context.CreateNew<DropItemGroup>();
            old.Description = "old";
            old.Chance = 0.5;
            old.Monster = worm;
            old.PossibleItems.Add(configuration.Items.First(i => i.Name == "Jewel of Bless"));
            worm.DropItemGroups.Add(old);
            configuration.DropItemGroups.Add(old);
        }

        var update = new AddSeaWormUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        Assert.That(configuration.Monsters.Count(m => m.Number == SeaWorm), Is.EqualTo(1));
        Assert.That(worm.DropItemGroups.Any(g => (string)g.Description == "old"), Is.False);
        AssertDrops(worm, configuration);
    }

    /// <summary>
    /// Tests that the installer does nothing on a new database, which has the update installed already.
    /// </summary>
    [Test]
    public async Task InstallerDoesNothingOnANewDatabaseAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);

        Assert.That(await AddSeaWormInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False);
    }

    private static async Task<GameConfiguration> CreateConfigurationAsync(InMemoryPersistenceContextProvider provider)
    {
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }

    private static void AssertDrops(MonsterDefinition worm, GameConfiguration configuration)
    {
        Assert.That(worm.NumberOfMaximumItemDrops, Is.EqualTo(1));
        Assert.That(DefaultDropGenerator.HasCompleteOwnDropTable(worm), Is.True, "Exactly one item per kill, no zen, no bonus.");
        Assert.That(worm.DropItemGroups.Sum(g => g.Chance), Is.EqualTo(1.0).Within(1e-9));
        Assert.That(worm.DropItemGroups.All(g => g.Monster == worm && configuration.DropItemGroups.Contains(g)), Is.True);

        AssertGroup(worm, "Pink Chocolate Box", 0.0333, 0, "Pink Chocolate Box");
        AssertGroup(worm, "Blue Chocolate Box", 0.0333, 0, "Blue Chocolate Box");
        AssertGroup(worm, "Box of Luck", 0.0333, 0, "Box of Luck");
        AssertGroup(worm, "Silver Box", 0.01, 0, "Silver Box");

        AssertGroup(worm, "Star of the Sacred Birth", 0.20, 1, "Box of Luck");
        AssertGroup(worm, "Jewel", 0.2967, 0, "Jewel of Bless", "Jewel of Soul", "Jewel of Life", "Jewel of Chaos", "Jewel of Creation", "Gemstone");
        AssertGroup(worm, "Cherry Blossom Play-Box", 0.1434, 0, "Cherry Blossom Play-Box");

        var fruits = worm.DropItemGroups.Where(g => ((string)g.Description).Contains("Fruit", StringComparison.Ordinal)).ToList();
        Assert.That(fruits, Has.Count.EqualTo(5));
        Assert.That(fruits.Select(g => g.ItemLevel).OrderBy(l => l), Is.EqualTo(new byte?[] { 0, 1, 2, 3, 4 }));
        Assert.That(fruits.All(g => g.PossibleItems.Single().Name == "Fruits"), Is.True);
        Assert.That(fruits.Sum(g => g.Chance), Is.EqualTo(0.25).Within(1e-9));
    }

    private static void AssertGroup(MonsterDefinition worm, string name, double chance, byte level, params string[] itemNames)
    {
        var group = worm.DropItemGroups.Single(g => (string)g.Description == $"Sea Worm: {name}");
        Assert.That(group.Chance, Is.EqualTo(chance).Within(1e-9), name);
        Assert.That(group.ItemLevel, Is.EqualTo(level), name);
        Assert.That(group.PossibleItems.Select(i => (string)i.Name).OrderBy(n => n), Is.EqualTo(itemNames.OrderBy(n => n)), name);
    }
}
