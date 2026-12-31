// <copyright file="ShopRingTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Checks the bonus of the rings from the X shop with the real item data.
/// </summary>
[TestFixture]
public class ShopRingTests
{
    private const byte PetSlot = 8;

    private GameContext _game = null!;

    /// <summary>Creates a game with the real item data and the live balance.</summary>
    [OneTimeSetUp]
    public async Task SetUpAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(provider, NullLoggerFactory.Instance).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        await new PetAndSealBalanceUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await new XShopBalanceUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var mapInitializer = new MapInitializer(configuration, new NullLogger<MapInitializer>(), NullDropGenerator.Instance, null);
        this._game = new GameContext(configuration, provider, mapInitializer, new NullLoggerFactory(), new PlugInManager(new List<PlugInConfiguration>(), new NullLoggerFactory(), null, null), NullDropGenerator.Instance, new ConfigurationChangeMediator());
        mapInitializer.PlugInManager = this._game.PlugInManager;
        mapInitializer.PathFinderPool = this._game.PathFinderPool;
    }

    /// <summary>A Skeleton ring without any item option gives experience with a Pet Skeleton.</summary>
    [Test]
    public async Task SkeletonRingAddsExperienceWithPetSkeletonAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync(this._game).ConfigureAwait(false);
        var ring = await this.WearAsync(player, 122, InventoryConstants.Ring1Slot).ConfigureAwait(false);
        Assert.That(player.Attributes![Stats.BonusExperienceRate], Is.Zero);
        var pet = await this.WearAsync(player, 123, PetSlot).ConfigureAwait(false);
        Assert.That(player.Attributes[Stats.BonusExperienceRate], Is.EqualTo(0.2f).Within(0.001f));
        Assert.That(player.Attributes[Stats.ExcellentDamageChance], Is.EqualTo(0.05f).Within(0.001f));
        await player.Inventory!.RemoveItemAsync(ring).ConfigureAwait(false);
        Assert.That(player.Attributes[Stats.BonusExperienceRate], Is.EqualTo(0.1f).Within(0.001f));
        await player.Inventory.RemoveItemAsync(pet).ConfigureAwait(false);
        Assert.That(player.Attributes![Stats.BonusExperienceRate], Is.Zero);
    }

    /// <summary>Only the ring in the first ring slot counts; the second one takes over when the first one is taken off.</summary>
    /// <param name="first">The ring number in the first slot.</param>
    /// <param name="second">The ring number in the second slot.</param>
    [TestCase((short)76, (short)76)]
    [TestCase((short)76, (short)122)]
    [TestCase((short)122, (short)20)]
    [TestCase((short)20, (short)76)]
    public async Task OnlyOneShopRingGivesItsBonusAsync(short first, short second)
    {
        var alone = await this.BonusOfAsync(first).ConfigureAwait(false);
        var secondAlone = await this.BonusOfAsync(second).ConfigureAwait(false);

        var player = await PlayerTestHelper.CreatePlayerAsync(this._game).ConfigureAwait(false);
        var ring = await this.WearAsync(player, first, InventoryConstants.Ring1Slot).ConfigureAwait(false);
        await this.WearAsync(player, second, InventoryConstants.Ring2Slot).ConfigureAwait(false);
        Assert.That(Bonus(player), Is.EqualTo(alone));

        await player.Inventory!.RemoveItemAsync(ring).ConfigureAwait(false);
        Assert.That(Bonus(player), Is.EqualTo(secondAlone));

        await player.Inventory.AddItemAsync(InventoryConstants.Ring1Slot, ring).ConfigureAwait(false);
        Assert.That(Bonus(player), Is.EqualTo(alone));
    }

    /// <summary>A second ring which is worn first also stops counting once the first slot is filled.</summary>
    [Test]
    public async Task FillingTheFirstSlotLaterStopsTheSecondRingAsync()
    {
        var alone = await this.BonusOfAsync(76).ConfigureAwait(false);
        var player = await PlayerTestHelper.CreatePlayerAsync(this._game).ConfigureAwait(false);
        await this.WearAsync(player, 122, InventoryConstants.Ring2Slot).ConfigureAwait(false);
        await this.WearAsync(player, 76, InventoryConstants.Ring1Slot).ConfigureAwait(false);
        Assert.That(Bonus(player), Is.EqualTo(alone));
    }

    /// <summary>A bought ring does not wear out; a worn-out old ring lets the second ring take over at once.</summary>
    [Test]
    public async Task RentedRingDoesNotWearAndWornOutRingHandsOverAsync()
    {
        var secondAlone = await this.BonusOfAsync(76).ConfigureAwait(false);
        var player = await PlayerTestHelper.CreatePlayerAsync(this._game).ConfigureAwait(false);
        var ring = await this.WearAsync(player, 20, InventoryConstants.Ring1Slot).ConfigureAwait(false);
        await this.WearAsync(player, 76, InventoryConstants.Ring2Slot).ConfigureAwait(false);
        var hit = new HitInfo(uint.MaxValue / 2, 0, DamageAttributes.Undefined);

        ring.RentalExpiresAt = DateTime.UtcNow.AddDays(1);
        var durability = ring.Durability;
        await player.DecreaseDefenseItemDurabilityAsync(ring, hit).ConfigureAwait(false);
        Assert.That(ring.Durability, Is.EqualTo(durability));

        ring.RentalExpiresAt = null;
        await player.DecreaseDefenseItemDurabilityAsync(ring, hit).ConfigureAwait(false);
        Assert.That(ring.Durability, Is.Zero);
        Assert.That(Bonus(player), Is.EqualTo(secondAlone));
    }

    private static (float Damage, float Late, float Curse, float Excellent, float Speed, float Money) Bonus(Player player)
        => (player.Attributes![Stats.PhysicalBaseDmg], player.Attributes[Stats.FinalDamageBonus], player.Attributes[Stats.CurseBaseDmg],
            player.Attributes[Stats.ExcellentDamageChance], player.Attributes[Stats.AttackSpeedAny], player.Attributes[Stats.MoneyAmountRate]);

    private async ValueTask<(float Damage, float Late, float Curse, float Excellent, float Speed, float Money)> BonusOfAsync(short ring)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync(this._game).ConfigureAwait(false);
        await this.WearAsync(player, ring, InventoryConstants.Ring1Slot).ConfigureAwait(false);
        return Bonus(player);
    }

    private async ValueTask<Item> WearAsync(Player player, short number, byte slot)
    {
        var item = player.PersistenceContext.CreateNew<Item>();
        item.Definition = this._game.Configuration.Items.Single(i => i.Group == 13 && i.Number == number);
        item.Durability = item.Definition.Durability;
        Assert.That(await player.Inventory!.AddItemAsync(slot, item).ConfigureAwait(false), Is.True);
        return item;
    }
}
