// <copyright file="BarShopExpansionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the Lorencia bar shop expansion (Thompson 231 with the shields, Lumen 255 with the Blessed weapons).
/// </summary>
[TestFixture]
internal class BarShopExpansionTest
{
    private const int Width = 8;
    private const int Height = 15;
    private const short ThompsonNpcNumber = 231;
    private const short LumenNpcNumber = 255;
    private const short LorenciaMapNumber = 0;

    private static readonly short[] ShieldNumbers = { 22, 23, 24, 25, 26, 27, 28, 30, 31, 32, 33, 34 };

    private static readonly (byte Group, short Number)[] BlessedWeapons =
    {
        (0, 51), (0, 61), (2, 25), (4, 30), (5, 49), (5, 50),
    };

    /// <summary>
    /// Tests that a new database has Thompson stocked with the 24 shield listings, no overlaps, and that he is spawned in Lorencia.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ThompsonHasShieldShopAndSpawnAsync()
    {
        var config = await CreateGameConfigurationAsync().ConfigureAwait(false);
        var store = config.Monsters.Single(m => m.Number == ThompsonNpcNumber).MerchantStore!;

        Assert.That(store.Items.Count, Is.EqualTo(ShieldNumbers.Length * 2), "shield listings");
        foreach (var number in ShieldNumbers)
        {
            Assert.That(store.Items.Count(i => i.Definition!.Group == 6 && i.Definition.Number == number && i.Level == 0), Is.EqualTo(1), $"+0 shield {number}");
            Assert.That(store.Items.Count(i => i.Definition!.Group == 6 && i.Definition.Number == number && i.Level == 7), Is.EqualTo(1), $"exc+7 shield {number}");
        }

        Assert.That(store.Items.Any(i => i.Definition!.Number == 29), Is.False, "Lightning shield (29) must not be listed");
        Assert.That(store.Items.Where(i => i.Level == 7).All(i => i.ItemOptions.Any()), Is.True, "exc shields carry an option");
        AssertNoOverlap(store);

        var lorencia = config.Maps.Single(m => m.Number == LorenciaMapNumber);
        var spawn = lorencia.MonsterSpawns.SingleOrDefault(s => s.MonsterDefinition?.Number == ThompsonNpcNumber);
        Assert.That(spawn, Is.Not.Null, "Thompson spawn");
        Assert.That(spawn!.X1, Is.EqualTo(125));
        Assert.That(spawn.Y1, Is.EqualTo(135));
    }

    /// <summary>
    /// Tests that Lumen has the Blessed weapons at +0 and excellent +7, with the Invisible set below the Blessed ones, no overlaps.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task LumenHasBlessedWeaponsWithInvisibleAtBottomAsync()
    {
        var config = await CreateGameConfigurationAsync().ConfigureAwait(false);
        var store = config.Monsters.Single(m => m.Number == LumenNpcNumber).MerchantStore!;

        foreach (var (group, number) in BlessedWeapons)
        {
            Assert.That(store.Items.Count(i => i.Definition!.Group == group && i.Definition.Number == number && i.Level == 0), Is.EqualTo(1), $"+0 blessed {group}:{number}");
            var exc = store.Items.SingleOrDefault(i => i.Definition!.Group == group && i.Definition.Number == number && i.Level == 7);
            Assert.That(exc, Is.Not.Null, $"exc+7 blessed {group}:{number}");
            Assert.That(exc!.ItemOptions.Any(), Is.True, $"exc+7 blessed {group}:{number} option");
        }

        AssertNoOverlap(store);

        var blessedBottomRow = store.Items.Where(IsBlessed).Max(i => (i.ItemSlot / Width) + i.Definition!.Height);
        var invisibleTopRow = store.Items.Where(IsInvisible).Min(i => i.ItemSlot / Width);
        Assert.That(invisibleTopRow, Is.GreaterThanOrEqualTo(blessedBottomRow), "Invisible set sits below the Blessed weapons");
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

            // Undo the expansion: remove the Thompson spawn and Blessed listings, and the update record.
            var lorencia = config.Maps.Single(m => m.Number == LorenciaMapNumber);
            foreach (var spawn in lorencia.MonsterSpawns.Where(s => s.MonsterDefinition?.Number == ThompsonNpcNumber).ToList())
            {
                lorencia.MonsterSpawns.Remove(spawn);
                await context.DeleteAsync(spawn).ConfigureAwait(false);
            }

            var lumen = config.Monsters.Single(m => m.Number == LumenNpcNumber).MerchantStore!;
            foreach (var blessed in lumen.Items.Where(IsBlessed).ToList())
            {
                lumen.Items.Remove(blessed);
                await context.DeleteAsync(blessed).ConfigureAwait(false);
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
        Assert.That(thompson.Items.Count, Is.EqualTo(ShieldNumbers.Length * 2), "shield listings after install");
        var persistedLumen = persisted.Monsters.Single(m => m.Number == LumenNpcNumber).MerchantStore!;
        Assert.That(persistedLumen.Items.Count(IsBlessed), Is.EqualTo(BlessedWeapons.Length * 2), "blessed listings after install");
    }

    private static bool IsBlessed(Item item) =>
        item.Definition is { } d && BlessedWeapons.Any(b => b.Group == d.Group && b.Number == d.Number);

    private static bool IsInvisible(Item item) =>
        item.Definition is { } d && d.Group is 7 or 8 or 9 or 10 or 11;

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
