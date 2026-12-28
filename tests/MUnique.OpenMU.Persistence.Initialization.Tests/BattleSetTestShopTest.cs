// <copyright file="BattleSetTestShopTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.Updates;

/// <summary>
/// Tests the temporary Lorencia shops which sell the Battle sets while they're being tried out.
/// </summary>
[TestFixture]
public class BattleSetTestShopTest
{
    private static readonly short[] Shopkeepers = [244, 417];

    private GameConfiguration _configuration = null!;

    /// <summary>
    /// Creates a new database and applies the update twice.
    /// </summary>
    /// <returns>The task.</returns>
    [OneTimeSetUp]
    public async Task SetUpAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        this._configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var update = new BattleSetTestShopUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), this._configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), this._configuration).ConfigureAwait(false);
    }

    private static bool IsBattlePiece(ItemDefinition item) => item.Group is >= 7 and <= 11 && item.Number is >= 90 and <= 96;

    private ICollection<Item> Stock(short number) => this._configuration.Monsters.Single(m => m.Number == number).MerchantStore!.Items;

    /// <summary>
    /// Every piece is sold once, cheaply, at +0 with Luck.
    /// </summary>
    [Test]
    public void SellsEveryPieceOnce()
    {
        var listings = Shopkeepers.SelectMany(this.Stock).Where(item => IsBattlePiece(item.Definition!)).ToList();

        Assert.That(listings.Select(item => item.Definition), Is.Unique);
        Assert.That(listings, Has.Count.EqualTo(this._configuration.Items.Count(IsBattlePiece)).And.Count.EqualTo(33));
        Assert.That(listings.Select(item => item.StorePrice), Is.All.EqualTo(10_000));
        Assert.That(listings.Select(item => (int)item.Level), Is.All.EqualTo(0));
        Assert.That(listings.Select(item => item.Durability), Is.All.EqualTo((double)byte.MaxValue));
        Assert.That(listings.All(item => item.ItemOptions.Single().ItemOption!.OptionType == ItemOptionTypes.Luck), Is.True);
    }

    /// <summary>
    /// Nothing in the two shop windows overlaps or sticks out.
    /// </summary>
    [Test]
    public void TheShopWindowsAreTidy()
    {
        foreach (var number in Shopkeepers)
        {
            var cells = new HashSet<int>();
            foreach (var item in this.Stock(number))
            {
                var (column, row) = (item.ItemSlot % 8, item.ItemSlot / 8);
                Assert.That(column + item.Definition!.Width, Is.LessThanOrEqualTo(8), item.Definition.Name.ToString());
                Assert.That(row + item.Definition.Height, Is.LessThanOrEqualTo(15), item.Definition.Name.ToString());
                for (var y = 0; y < item.Definition.Height; y++)
                {
                    for (var x = 0; x < item.Definition.Width; x++)
                    {
                        Assert.That(cells.Add(((row + y) * 8) + column + x), Is.True, $"{number}: {item.Definition.Name}");
                    }
                }
            }
        }
    }

    /// <summary>
    /// Both shopkeepers stand once on a free tile of the Lorencia town.
    /// </summary>
    [Test]
    public void TheShopkeepersStandInLorencia()
    {
        var lorencia = this._configuration.Maps.Single(m => m.Number == 0 && m.Discriminator == 0);
        var terrain = new GameMapTerrain(lorencia);
        var taken = lorencia.MonsterSpawns.Where(s => s.X1 == s.X2 && s.Y1 == s.Y2).Select(s => (s.X1, s.Y1)).ToList();

        foreach (var number in Shopkeepers)
        {
            var spawn = lorencia.MonsterSpawns.Single(s => s.MonsterDefinition!.Number == number);
            Assert.That(terrain.WalkMap[spawn.X1, spawn.Y1], Is.True, $"walkable {number}");
            Assert.That(terrain.SafezoneMap[spawn.X1, spawn.Y1], Is.True, $"safezone {number}");
            Assert.That(taken.Count(t => t == (spawn.X1, spawn.Y1)), Is.EqualTo(1), $"free tile {number}");
        }
    }
}
