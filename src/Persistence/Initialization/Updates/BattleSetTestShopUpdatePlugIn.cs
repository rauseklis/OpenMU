// <copyright file="BattleSetTestShopUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sells the Battle sets cheaply in Lorencia while they're being tried out: Caren the Barmaid (244) and Marce (417)
/// are placed in the town with them. This is temporary; the sets are meant to be bought from Roland with Honour Points.
/// A new database doesn't get these shops.
/// </summary>
[PlugIn]
[Guid("5C0E9A7B-6D41-4B8F-9E2A-31C7F04D8B65")]
public sealed class BattleSetTestShopUpdatePlugIn : UpdatePlugInBase
{
    private const int Price = 10_000;
    private const int ShopWidth = 8;
    private const int ShopHeight = 15;

    // The sets of each shopkeeper, so that the pieces of a set stay together.
    private static readonly (short Npc, byte X, byte Y, short[] Sets)[] Shops =
    [
        (244, 134, 127, [90, 91, 92, 93]),
        (417, 136, 127, [94, 95, 96]),
    ];

    /// <inheritdoc />
    public override string Name => "Battle set test shop";

    /// <inheritdoc />
    public override string Description => "Sells the Battle sets for 10,000 Zen a piece at Caren and Marce in Lorencia, while they're being tried out.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.BattleSetTestShop;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 28, 1, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var lorencia = gameConfiguration.Maps.First(map => map.Number == VersionSeasonSix.Maps.Lorencia.Number);
        var luck = gameConfiguration.ItemOptions
            .SelectMany(definition => definition.PossibleOptions)
            .First(option => option.OptionType == ItemOptionTypes.Luck);

        foreach (var (npcNumber, x, y, sets) in Shops)
        {
            var npc = gameConfiguration.Monsters.Single(monster => monster.Number == npcNumber);
            var store = npc.MerchantStore ?? throw new InvalidOperationException($"NPC {npcNumber} has no merchant store.");
            var occupied = new bool[ShopWidth * ShopHeight];
            foreach (var listed in store.Items)
            {
                Occupy(occupied, listed.ItemSlot, listed.Definition!);
            }

            var pieces = gameConfiguration.Items
                .Where(item => item.Group is >= 7 and <= 11 && sets.Contains(item.Number))
                .OrderBy(item => item.Number).ThenBy(item => item.Group)
                .Where(item => store.Items.All(listed => !Equals(listed.Definition, item)))
                .ToList();
            foreach (var definition in pieces)
            {
                var slot = FindFreeSlot(occupied, definition);
                var listing = context.CreateNew<Item>();
                listing.Definition = definition;
                listing.ItemSlot = (byte)slot;
                listing.Durability = definition.Durability;
                listing.StorePrice = Price;

                var option = context.CreateNew<ItemOptionLink>();
                option.ItemOption = luck;
                option.Level = 1;
                listing.ItemOptions.Add(option);

                store.Items.Add(listing);
                Occupy(occupied, slot, definition);
            }

            if (lorencia.MonsterSpawns.All(spawn => spawn.MonsterDefinition?.Number != npcNumber))
            {
                var area = context.CreateNew<MonsterSpawnArea>();
                lorencia.MonsterSpawns.Add(area);
                area.GameMap = lorencia;
                area.MonsterDefinition = npc;
                area.Quantity = 1;
                area.SpawnTrigger = SpawnTrigger.Automatic;
                area.Direction = Direction.SouthWest;
                area.X1 = area.X2 = x;
                area.Y1 = area.Y2 = y;
            }
        }

        return ValueTask.CompletedTask;
    }

    private static void Occupy(bool[] occupied, int slot, ItemDefinition definition)
    {
        for (var row = 0; row < definition.Height; row++)
        {
            for (var column = 0; column < definition.Width; column++)
            {
                occupied[slot + (row * ShopWidth) + column] = true;
            }
        }
    }

    private static int FindFreeSlot(bool[] occupied, ItemDefinition definition)
    {
        for (var slot = 0; slot < occupied.Length; slot++)
        {
            if ((slot % ShopWidth) + definition.Width <= ShopWidth
                && (slot / ShopWidth) + definition.Height <= ShopHeight
                && Enumerable.Range(0, definition.Width * definition.Height)
                    .All(i => !occupied[slot + (i / definition.Width * ShopWidth) + (i % definition.Width)]))
            {
                return slot;
            }
        }

        throw new InvalidOperationException($"The shop has no free space left for {definition.Name}.");
    }
}
