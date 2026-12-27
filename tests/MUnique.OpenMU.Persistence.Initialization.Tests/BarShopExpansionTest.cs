// <copyright file="BarShopExpansionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the Lorencia bar shop expansion: Thompson (231) stocked with the preview shields and the Blessed weapons at +0, spawned in Lorencia.
/// </summary>
[TestFixture]
internal class BarShopExpansionTest
{
    private const int Width = 8;
    private const int Height = 15;
    private const short ThompsonNpcNumber = 231;
    private const short LorenciaMapNumber = 0;

    private static readonly short[] ShieldNumbers = { 22, 23, 24, 25, 26, 27, 28, 30, 31, 32, 33, 34 };

    private static readonly (byte Group, short Number)[] BlessedWeapons =
    {
        (0, 51), (0, 61), (2, 25), (4, 30), (5, 49), (5, 50),
    };

    /// <summary>
    /// Tests that a new database has Thompson stocked with the twelve shields and six Blessed weapons at +0, without overlaps, and that he is spawned on a walkable bar tile.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ThompsonHasShieldsAndBlessedWeaponsAndSpawnAsync()
    {
        var config = await CreateGameConfigurationAsync().ConfigureAwait(false);
        var store = config.Monsters.Single(m => m.Number == ThompsonNpcNumber).MerchantStore!;

        Assert.That(store.Items.Count, Is.EqualTo(ShieldNumbers.Length + BlessedWeapons.Length), "all listings");
        foreach (var number in ShieldNumbers)
        {
            Assert.That(store.Items.Count(i => i.Definition!.Group == 6 && i.Definition.Number == number && i.Level == 0), Is.EqualTo(1), $"+0 shield {number}");
        }

        foreach (var (group, number) in BlessedWeapons)
        {
            Assert.That(store.Items.Count(i => i.Definition!.Group == group && i.Definition.Number == number && i.Level == 0), Is.EqualTo(1), $"+0 blessed {group}:{number}");
        }

        Assert.That(store.Items.Any(i => i.Definition!.Group == 6 && i.Definition.Number == 29), Is.False, "Lightning shield (29) must not be listed");
        Assert.That(store.Items.All(i => i.Level == 0), Is.True, "all listings are +0");
        AssertNoOverlap(store);

        var lorencia = config.Maps.Single(m => m.Number == LorenciaMapNumber);
        var spawn = lorencia.MonsterSpawns.SingleOrDefault(s => s.MonsterDefinition?.Number == ThompsonNpcNumber);
        Assert.That(spawn, Is.Not.Null, "Thompson spawn");
        Assert.That(spawn!.X1, Is.EqualTo(132));
        Assert.That(spawn.Y1, Is.EqualTo(127));
    }

    /// <summary>
    /// Tests that the startup installer applies the expansion once on a database that lacks it.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StartupInstallerAppliesExpansionOnceAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);

        using (var context = contextProvider.CreateNewContext())
        {
            var config = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();

            // Undo the expansion: remove the Thompson spawn and the update record.
            var lorencia = config.Maps.Single(m => m.Number == LorenciaMapNumber);
            foreach (var spawn in lorencia.MonsterSpawns.Where(s => s.MonsterDefinition?.Number == ThompsonNpcNumber).ToList())
            {
                lorencia.MonsterSpawns.Remove(spawn);
                await context.DeleteAsync(spawn).ConfigureAwait(false);
            }

            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.BarShopExpansion).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await BarShopExpansionInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.True);
        Assert.That(await BarShopExpansionInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.False);

        using var reloaded = contextProvider.CreateNewContext();
        var persisted = (await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var thompson = persisted.Monsters.Single(m => m.Number == ThompsonNpcNumber).MerchantStore!;
        Assert.That(thompson.Items.Count, Is.EqualTo(ShieldNumbers.Length + BlessedWeapons.Length), "listings after install");
        var lorenciaReloaded = persisted.Maps.Single(m => m.Number == LorenciaMapNumber);
        Assert.That(lorenciaReloaded.MonsterSpawns.Any(s => s.MonsterDefinition?.Number == ThompsonNpcNumber), Is.True, "Thompson respawned after install");
    }

    private static void AssertNoOverlap(ItemStorage store)
    {
        var occupied = new bool[Width * Height];
        foreach (var item in store.Items)
        {
            var def = item.Definition!;
            Assert.That((item.ItemSlot % Width) + def.Width, Is.LessThanOrEqualTo(Width), "item within width");
            Assert.That((item.ItemSlot / Width) + def.Height, Is.LessThanOrEqualTo(Height), "item within height");
            for (var r = 0; r < def.Height; r++)
            {
                for (var c = 0; c < def.Width; c++)
                {
                    var idx = item.ItemSlot + (r * Width) + c;
                    Assert.That(occupied[idx], Is.False, $"cell {idx} not double-used");
                    occupied[idx] = true;
                }
            }
        }
    }

    private static async Task<GameConfiguration> CreateGameConfigurationAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }
}
