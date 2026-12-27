// <copyright file="BarShopExpansion.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;

/// <summary>
/// Expands the Lorencia bar shops:
/// <list type="bullet">
/// <item>Thompson the Merchant (231) is placed next to Lumen in the bar and his stock is replaced with the twelve
/// preview shields (group 6, numbers 22-34 except the dropped Lightning shield 29), each at +0 and as an
/// excellent +7 item.</item>
/// <item>Lumen the Barmaid (255) gets the six Blessed Archangel weapons added at +0 and as excellent +7 items, and
/// her whole stock is repacked so the Blessed weapons sit at the top, the normal stock in the middle and the
/// Invisible armor set grouped at the very bottom.</item>
/// </list>
/// The items are purchasable (the price is calculated from the item). The excellent items carry one excellent
/// option so their excellent appearance can be previewed.
/// </summary>
internal sealed class BarShopExpansion : InitializerBase
{
    private const short ThompsonNpcNumber = 231;
    private const short LumenNpcNumber = 255;
    private const int ShopWidth = 8;
    private const int ShopHeight = 15;
    private const byte ExcellentLevel = 7;
    private const byte ThompsonSpawnX = 125;
    private const byte ThompsonSpawnY = 135;

    // The twelve preview shields to show (group 6). The Lightning shield (29) was dropped and is not listed.
    private static readonly short[] ShieldNumbers = { 22, 23, 24, 25, 26, 27, 28, 30, 31, 32, 33, 34 };

    // The six Blessed Archangel weapons (group, number).
    private static readonly (byte Group, short Number)[] BlessedWeapons =
    {
        (0, 51),
        (0, 61),
        (2, 25),
        (4, 30),
        (5, 49),
        (5, 50),
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="BarShopExpansion"/> class.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    public BarShopExpansion(IContext context, GameConfiguration gameConfiguration)
        : base(context, gameConfiguration)
    {
    }

    /// <inheritdoc />
    public override void Initialize()
    {
        this.ConfigureThompsonShieldShop();
        this.ConfigureLumenShop();
        this.SpawnThompson();
    }

    private static bool IsBlessed(Item item) =>
        item.Definition is { } d && BlessedWeapons.Any(b => b.Group == d.Group && b.Number == d.Number);

    private static bool IsInvisiblePiece(Item item) =>
        item.Definition is { } d && d.Number == InvisibleArmors.Number && d.Group is 7 or 8 or 9 or 10 or 11;

    private static int FindFreeSlot(bool[] occupied, int width, int height)
    {
        for (var slot = 0; slot < occupied.Length; slot++)
        {
            if (Fits(occupied, slot, width, height))
            {
                return slot;
            }
        }

        throw new InvalidOperationException("The Lorencia bar shop has no free space left for an item.");
    }

    private static int FindFreeSlotFromBottom(bool[] occupied, int width, int height)
    {
        for (var row = ShopHeight - height; row >= 0; row--)
        {
            for (var column = 0; column <= ShopWidth - width; column++)
            {
                var slot = (row * ShopWidth) + column;
                if (Fits(occupied, slot, width, height))
                {
                    return slot;
                }
            }
        }

        throw new InvalidOperationException("The Lorencia bar shop has no free space left for the Invisible set.");
    }

    private static bool Fits(bool[] occupied, int slot, int width, int height)
    {
        if (((slot % ShopWidth) + width) > ShopWidth || ((slot / ShopWidth) + height) > ShopHeight)
        {
            return false;
        }

        for (var row = 0; row < height; row++)
        {
            for (var column = 0; column < width; column++)
            {
                if (occupied[slot + (row * ShopWidth) + column])
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static void Occupy(bool[] occupied, int slot, int width, int height)
    {
        for (var row = 0; row < height; row++)
        {
            for (var column = 0; column < width; column++)
            {
                occupied[slot + (row * ShopWidth) + column] = true;
            }
        }
    }

    private void ConfigureThompsonShieldShop()
    {
        var thompson = this.GameConfiguration.Monsters.Single(monster => monster.Number == ThompsonNpcNumber);
        var store = thompson.MerchantStore ?? throw new InvalidOperationException("Thompson the Merchant has no merchant store.");

        // Replace the default stock with the preview shields only.
        foreach (var listing in store.Items.ToList())
        {
            store.Items.Remove(listing);
        }

        const int shieldsPerBand = ShopWidth / 2; // four 2x2 shields per two-row band.
        for (var version = 0; version < 2; version++)
        {
            var level = version == 0 ? (byte)0 : ExcellentLevel;
            var excellent = version == 1;
            for (var i = 0; i < ShieldNumbers.Length; i++)
            {
                var band = i / shieldsPerBand;
                var column = (i % shieldsPerBand) * 2;
                var row = (version * 6) + (band * 2);
                var itemSlot = (byte)((row * ShopWidth) + column);
                var definition = this.GameConfiguration.Items.Single(item => item.Group == 6 && item.Number == ShieldNumbers[i]);
                store.Items.Add(this.CreateListing(definition, itemSlot, level, excellent));
            }
        }
    }

    private void ConfigureLumenShop()
    {
        var lumen = this.GameConfiguration.Monsters.Single(monster => monster.Number == LumenNpcNumber);
        var store = lumen.MerchantStore ?? throw new InvalidOperationException("Lumen the Barmaid has no merchant store.");

        // Add the Blessed weapons at +0 and as excellent +7, if they are not listed yet.
        foreach (var (group, number) in BlessedWeapons)
        {
            var definition = this.GameConfiguration.Items.Single(item => item.Group == group && item.Number == number);
            if (!store.Items.Any(item => item.Definition == definition && item.Level == 0))
            {
                store.Items.Add(this.CreateListing(definition, 0, 0, false));
            }

            if (!store.Items.Any(item => item.Definition == definition && item.Level == ExcellentLevel))
            {
                store.Items.Add(this.CreateListing(definition, 0, ExcellentLevel, true));
            }
        }

        // Repack the whole shop: Blessed weapons at the top, the normal stock in the middle, the Invisible set
        // grouped at the very bottom, with every item lined up sequentially.
        var blessed = store.Items.Where(IsBlessed)
            .OrderBy(item => item.Definition!.Group).ThenBy(item => item.Definition!.Number).ThenBy(item => item.Level)
            .ToList();
        var invisible = store.Items.Where(IsInvisiblePiece)
            .OrderBy(item => item.Definition!.Group).ThenBy(item => item.Level)
            .ToList();
        var rest = store.Items.Except(blessed).Except(invisible)
            .OrderBy(item => item.Definition!.Group).ThenBy(item => item.Definition!.Number).ThenBy(item => item.Level)
            .ToList();

        var occupied = new bool[ShopWidth * ShopHeight];
        foreach (var item in blessed.Concat(rest))
        {
            var definition = item.Definition!;
            var itemSlot = FindFreeSlot(occupied, definition.Width, definition.Height);
            item.ItemSlot = (byte)itemSlot;
            Occupy(occupied, itemSlot, definition.Width, definition.Height);
        }

        // Place the Invisible set as low as possible so it stays grouped at the very bottom.
        foreach (var item in invisible)
        {
            var definition = item.Definition!;
            var itemSlot = FindFreeSlotFromBottom(occupied, definition.Width, definition.Height);
            item.ItemSlot = (byte)itemSlot;
            Occupy(occupied, itemSlot, definition.Width, definition.Height);
        }
    }

    private void SpawnThompson()
    {
        var lorencia = this.GameConfiguration.Maps.FirstOrDefault(map => map.Number == Lorencia.Number);
        if (lorencia is null || lorencia.MonsterSpawns.Any(spawn => spawn.MonsterDefinition?.Number == ThompsonNpcNumber))
        {
            return;
        }

        var thompson = this.GameConfiguration.Monsters.Single(monster => monster.Number == ThompsonNpcNumber);
        var spawnArea = this.Context.CreateNew<MonsterSpawnArea>();
        lorencia.MonsterSpawns.Add(spawnArea);
        spawnArea.SetGuid(ThompsonNpcNumber);
        spawnArea.GameMap = lorencia;
        spawnArea.MonsterDefinition = thompson;
        spawnArea.Quantity = 1;
        spawnArea.SpawnTrigger = SpawnTrigger.Automatic;
        spawnArea.Direction = Direction.SouthWest;
        spawnArea.X1 = ThompsonSpawnX;
        spawnArea.X2 = ThompsonSpawnX;
        spawnArea.Y1 = ThompsonSpawnY;
        spawnArea.Y2 = ThompsonSpawnY;
    }

    private Item CreateListing(ItemDefinition definition, byte itemSlot, byte level, bool excellent)
    {
        var item = this.Context.CreateNew<Item>();
        item.Definition = definition;
        item.ItemSlot = itemSlot;
        item.Durability = definition.Durability;
        item.Level = level;
        if (excellent)
        {
            var option = definition.PossibleItemOptions.SelectMany(group => group.PossibleOptions)
                .FirstOrDefault(possibleOption => possibleOption.OptionType == ItemOptionTypes.Excellent);
            if (option is not null)
            {
                var optionLink = this.Context.CreateNew<ItemOptionLink>();
                optionLink.ItemOption = option;
                item.ItemOptions.Add(optionLink);
            }
        }

        return item;
    }
}
