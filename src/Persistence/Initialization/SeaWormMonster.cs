// <copyright file="SeaWormMonster.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The Sea Worm (monster 50) for the Atlans Sea Worm invasion. The Season 6 data already defines it (with the values of
/// the original version 0.75 Sea Worm, through the Atlans map initializer), but never spawns it; only the invasion does.
/// Every kill drops exactly one item of its own drop table (see <see cref="Drops"/>), nothing else.
/// </summary>
internal static class SeaWormMonster
{
    /// <summary>The number of the Sea Worm monster.</summary>
    internal const short Number = 50;

    private const byte BoxGroup = 14;
    private const short BoxOfLuckNumber = 11;
    private const byte StarOfTheSacredBirthLevel = 1;
    private const short PinkChocolateBoxNumber = 32;
    private const short BlueChocolateBoxNumber = 34;
    private const short SilverBoxNumber = 124;
    private const byte FruitGroup = 13;
    private const short FruitNumber = 15;

    // The owner's choice: Pink and Blue Chocolate Box and Box of Luck 3.33% each, Silver Box 1%, Star 20%,
    // a fruit (any of the five kinds) 25%, a jewel 29.67% and a Cherry Blossom Play-Box 14.34%.
    private const short CherryBlossomPlayBoxNumber = 84;
    private const double SmallBoxChance = 0.0333;
    private const double SilverBoxChance = 0.01;
    private const double StarChance = 0.20;
    private const double FruitChance = 0.25;
    private const double JewelChance = 0.2967;
    private const double PlayBoxChance = 0.1434;
    private const int FruitKinds = 5;

    // Jewel of Bless, Soul, Life, Chaos, Creation and Gemstone (not Guardian, not Harmony), equally likely.
    private static readonly (byte Group, short Number)[] Jewels =
    [
        (14, 13),
        (14, 14),
        (14, 16),
        (12, 15),
        (14, 22),
        (14, 41),
    ];

    /// <summary>
    /// Gets the drop table: name, chance, possible items (group, number) and item level. The chances add up to 100%.
    /// </summary>
    internal static IReadOnlyList<SeaWormDrop> Drops { get; } = CreateDrops();

    /// <summary>
    /// Adds the Sea Worm monster definition if it doesn't exist yet (normally it exists already, see the class remarks).
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns><c>true</c> if it was added.</returns>
    internal static bool AddMissing(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Monsters.Any(m => m.Number == Number))
        {
            return false;
        }

        var monster = context.CreateNew<MonsterDefinition>();
        gameConfiguration.Monsters.Add(monster);
        monster.Number = Number;
        monster.Designation = "Sea Worm";
        monster.MoveRange = 3;
        monster.AttackRange = 4;
        monster.ViewRange = 7;
        monster.MoveDelay = TimeSpan.FromMilliseconds(400);
        monster.AttackDelay = TimeSpan.FromMilliseconds(1400);
        monster.RespawnDelay = TimeSpan.FromSeconds(150);
        monster.Attribute = 2;
        monster.NumberOfMaximumItemDrops = 1;
        var attributes = new Dictionary<AttributeDefinition, float>
        {
            { Stats.Level, 74 },
            { Stats.MaximumHealth, 19000 },
            { Stats.MinimumPhysBaseDmg, 250 },
            { Stats.MaximumPhysBaseDmg, 310 },
            { Stats.DefenseBase, 200 },
            { Stats.AttackRatePvm, 430 },
            { Stats.DefenseRatePvm, 125 },
            { Stats.PoisonResistance, 12f / 255 },
            { Stats.IceResistance, 12f / 255 },
            { Stats.WaterResistance, 12f / 255 },
            { Stats.FireResistance, 12f / 255 },
        };
        monster.AddAttributes(attributes, context, gameConfiguration);
        monster.SetGuid(monster.Number);
        return true;
    }

    /// <summary>
    /// Adds the drop table to the Sea Worm if it has no drops of its own yet. Running it again changes nothing.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns><c>true</c> if the drops were added.</returns>
    internal static bool AddMissingDrops(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == Number) is not { } monster
            || monster.DropItemGroups.Count > 0)
        {
            return false;
        }

        monster.NumberOfMaximumItemDrops = 1;
        foreach (var drop in Drops)
        {
            var group = context.CreateNew<DropItemGroup>();
            group.Description = $"{monster.Designation}: {drop.Name}";
            group.Chance = drop.Chance;
            group.ItemLevel = drop.ItemLevel;
            group.ItemType = SpecialItemType.None;
            group.Monster = monster;
            foreach (var (itemGroup, itemNumber) in drop.Items)
            {
                group.PossibleItems.Add(gameConfiguration.Items.First(item => item.Group == itemGroup && item.Number == itemNumber));
            }

            monster.DropItemGroups.Add(group);
            gameConfiguration.DropItemGroups.Add(group);
        }

        return true;
    }

    /// <summary>
    /// Replaces the drops of the Sea Worm by its drop table: its old drop groups (if any) are deleted.
    /// Running it again gives the same result. The Sea Worm spawns only in the invasion, so nothing else changes.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns><c>true</c> if the Sea Worm exists and got its drops.</returns>
    internal static async ValueTask<bool> ReplaceDropsAsync(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == Number) is not { } monster)
        {
            return false;
        }

        foreach (var group in monster.DropItemGroups.ToList())
        {
            monster.DropItemGroups.Remove(group);
            gameConfiguration.DropItemGroups.Remove(group);
            await context.DeleteAsync(group).ConfigureAwait(false);
        }

        return AddMissingDrops(context, gameConfiguration);
    }

    private static List<SeaWormDrop> CreateDrops()
    {
        var drops = new List<SeaWormDrop>
        {
            new("Pink Chocolate Box", SmallBoxChance, [(BoxGroup, PinkChocolateBoxNumber)], 0),
            new("Blue Chocolate Box", SmallBoxChance, [(BoxGroup, BlueChocolateBoxNumber)], 0),
            new("Box of Luck", SmallBoxChance, [(BoxGroup, BoxOfLuckNumber)], 0),
            new("Silver Box", SilverBoxChance, [(BoxGroup, SilverBoxNumber)], 0),
            new("Star of the Sacred Birth", StarChance, [(BoxGroup, BoxOfLuckNumber)], StarOfTheSacredBirthLevel),
            new("Jewel", JewelChance, Jewels, 0),
            new("Cherry Blossom Play-Box", PlayBoxChance, [(BoxGroup, CherryBlossomPlayBoxNumber)], 0),
        };

        // The fruit kind is its item level (0 = Strength ... 4 = Command); one group per kind, equally likely.
        for (byte kind = 0; kind < FruitKinds; kind++)
        {
            drops.Add(new($"Fruit (kind {kind})", FruitChance / FruitKinds, [(FruitGroup, FruitNumber)], kind));
        }

        return drops;
    }

    /// <summary>
    /// One entry of the drop table of the Sea Worm.
    /// </summary>
    /// <param name="Name">The name.</param>
    /// <param name="Chance">The chance of a kill to drop it.</param>
    /// <param name="Items">The possible items (group, number); one of them drops, equally likely.</param>
    /// <param name="ItemLevel">The item level.</param>
    internal readonly record struct SeaWormDrop(string Name, double Chance, IReadOnlyList<(byte Group, short Number)> Items, byte ItemLevel);
}
