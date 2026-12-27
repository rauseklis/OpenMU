// <copyright file="BarShopExpansion.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;

/// <summary>
/// Expands the Lorencia bar: Thompson the Merchant (231) is spawned next to Lumen and his stock is replaced with the
/// twelve preview shields (group 6, numbers 22-34 except the dropped Lightning shield 29) and the six Blessed Archangel
/// weapons, each listed at +0 so their model can be seen and bought. Lumen's own shop is left untouched because it is
/// already full.
/// </summary>
internal sealed class BarShopExpansion : InitializerBase
{
    private const short ThompsonNpcNumber = 231;
    private const int ShopWidth = 8;
    private const int ShopHeight = 15;

    // Right next to Lumen the Barmaid (123,135) on the bar counter. Like Lumen, this is a no-move tile, which is fine
    // for a standing NPC; players open his shop across the counter just as they trade with Lumen.
    private const byte ThompsonSpawnX = 124;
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
        this.ConfigureThompsonShop();
        this.SpawnThompson();
    }

    private static int FindFreeSlot(bool[] occupied, int width, int height)
    {
        for (var slot = 0; slot < occupied.Length; slot++)
        {
            if (Fits(occupied, slot, width, height))
            {
                return slot;
            }
        }

        throw new InvalidOperationException("Thompson's shop has no free space left for an item.");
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

    private void ConfigureThompsonShop()
    {
        var thompson = this.GameConfiguration.Monsters.Single(monster => monster.Number == ThompsonNpcNumber);
        var store = thompson.MerchantStore ?? throw new InvalidOperationException("Thompson the Merchant has no merchant store.");

        // Replace the default stock with the preview shields and the Blessed weapons only.
        foreach (var listing in store.Items.ToList())
        {
            store.Items.Remove(listing);
        }

        var occupied = new bool[ShopWidth * ShopHeight];

        // The twelve shields, four 2x2 shields per two-row band, in the top rows.
        const int shieldsPerBand = ShopWidth / 2;
        for (var i = 0; i < ShieldNumbers.Length; i++)
        {
            var band = i / shieldsPerBand;
            var column = (i % shieldsPerBand) * 2;
            var slot = (band * 2 * ShopWidth) + column;
            var definition = this.GameConfiguration.Items.Single(item => item.Group == 6 && item.Number == ShieldNumbers[i]);
            store.Items.Add(this.CreateListing(definition, (byte)slot));
            Occupy(occupied, slot, definition.Width, definition.Height);
        }

        // The six Blessed weapons below the shields, each in the next free slot.
        foreach (var (group, number) in BlessedWeapons)
        {
            var definition = this.GameConfiguration.Items.Single(item => item.Group == group && item.Number == number);
            var slot = FindFreeSlot(occupied, definition.Width, definition.Height);
            store.Items.Add(this.CreateListing(definition, (byte)slot));
            Occupy(occupied, slot, definition.Width, definition.Height);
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

    private Item CreateListing(ItemDefinition definition, byte itemSlot)
    {
        var item = this.Context.CreateNew<Item>();
        item.Definition = definition;
        item.ItemSlot = itemSlot;
        item.Durability = definition.Durability;
        item.Level = 0;
        return item;
    }
}
