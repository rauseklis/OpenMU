// <copyright file="JewelDropRateTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;

/// <summary>
/// Tests the jewel drop rate: ordinary monsters drop a jewel with a chance of 0.085 %.
/// </summary>
[TestFixture]
public class JewelDropRateTests
{
    private static readonly (byte Group, short Number)[] Jewels = [(12, 15), (14, 13), (14, 14), (14, 16), (14, 22)];

    /// <summary>
    /// Tests that a new database only has jewels in the jewel drop group, with a chance of 0.085 %.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NewDatabaseHasOnlyJewelsAsync()
    {
        var (_, configuration) = await CreateAsync().ConfigureAwait(false);

        AssertJewelGroup(configuration);
    }

    /// <summary>
    /// Tests that the update changes an existing database once, and that the removed items still drop as random items.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task InstallerAppliesOnceAsync()
    {
        var (provider, _) = await CreateAsync().ConfigureAwait(false);

        // Puts the database back into the state before the update.
        using (var context = provider.CreateNewContext())
        {
            var old = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
            var group = JewelGroup(old);
            group.Chance = 0.0005;
            group.PossibleItems.Add(old.Items.Single(i => i.Group == 14 && i.Number == 9));
            group.PossibleItems.Add(old.Items.Single(i => i.Group == 13 && i.Number == 0));
            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.JewelDropRate).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await JewelDropRateInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.True, "first start");
        Assert.That(await JewelDropRateInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False, "second start");

        using var reloaded = provider.CreateNewContext();
        var result = (await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        AssertJewelGroup(result);
        Assert.That(result.Items.Single(i => i.Group == 14 && i.Number == 9).DropsFromMonsters, Is.True);
        Assert.That(result.Items.Single(i => i.Group == 13 && i.Number == 0).DropsFromMonsters, Is.True);
    }

    /// <summary>
    /// Tests that the lowering update changes a database which already has the 0.1 % of the earlier update.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task LoweringAppliesOnceAsync()
    {
        var (provider, _) = await CreateAsync().ConfigureAwait(false);
        using (var context = provider.CreateNewContext())
        {
            var old = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
            JewelGroup(old).Chance = 0.001;
            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.JewelDropLowered).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await JewelDropLoweredInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.True, "first start");
        Assert.That(await JewelDropLoweredInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False, "second start");

        using var reloaded = provider.CreateNewContext();
        AssertJewelGroup((await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single());
    }

    private static DropItemGroup JewelGroup(GameConfiguration configuration)
        => configuration.DropItemGroups.Single(g => g.ItemType == SpecialItemType.Jewel && g.PossibleItems.Any(i => i.Group == 14 && i.Number == 13) && configuration.Maps.Any(m => m.DropItemGroups.Contains(g)));

    private static void AssertJewelGroup(GameConfiguration configuration)
    {
        var group = JewelGroup(configuration);
        Assert.That(group.Chance, Is.EqualTo(0.00085));
        Assert.That(group.PossibleItems.Select(i => (i.Group, i.Number)), Is.EquivalentTo(Jewels));
    }

    private static async Task<(InMemoryPersistenceContextProvider Provider, GameConfiguration Configuration)> CreateAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(provider, NullLoggerFactory.Instance).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        return (provider, (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single());
    }
}
