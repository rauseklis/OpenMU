// <copyright file="GhostAndPouchMonsters.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// Defines the Fire Flame Ghost (monster 463) of the Fire Flame Ghost invasion and the Fortune Pouch (monster 365,
/// "Pouch of Blessing") of the Fortune Pouch event. The client already knows how to show both. They have no normal
/// spawn; only their events spawn them. Every kill drops exactly one item of the monster's own drop table, nothing else.
/// </summary>
internal static class GhostAndPouchMonsters
{
    /// <summary>The number of the Fire Flame Ghost.</summary>
    internal const short FireFlameGhostNumber = 463;

    /// <summary>The number of the Fortune Pouch.</summary>
    internal const short FortunePouchNumber = 365;

    private const byte FireAttribute = 2;

    private static readonly (byte Group, short Number) JewelOfBless = (14, 13);
    private static readonly (byte Group, short Number) JewelOfSoul = (14, 14);
    private static readonly (byte Group, short Number) JewelOfLife = (14, 16);
    private static readonly (byte Group, short Number) JewelOfChaos = (12, 15);
    private static readonly (byte Group, short Number) JewelOfCreation = (14, 22);
    private static readonly (byte Group, short Number) Gemstone = (14, 41);
    private static readonly (byte Group, short Number) JewelOfHarmony = (14, 42);
    private static readonly (byte Group, short Number) CherryBlossomPlayBox = (14, 84);

    /// <summary>
    /// Gets the monsters with their values and drop tables (the owner's choice).
    /// </summary>
    internal static IReadOnlyList<EventMonster> All { get; } =
    [
        new(
            FireFlameGhostNumber,
            "Fire Flame Ghost",
            new(110, 80000, 400, 450, 400, 1500, 1200, AttackRange: 1, AttackDelayMilliseconds: 2000, MoveRange: 3, ViewRange: 5),
            CreateGhostDrops()),
        new(
            FortunePouchNumber,
            "Fortune Pouch",
            new(100, 25000, 0, 0, 300, 0, 100, AttackRange: 1, AttackDelayMilliseconds: 2000, MoveRange: 3, ViewRange: 5),
            [
                new("Jewel of Bless", 0.20, [JewelOfBless], 0),
                new("Jewel of Soul", 0.20, [JewelOfSoul], 0),
                new("Jewel of Life", 0.20, [JewelOfLife], 0),
                new("Jewel of Chaos", 0.20, [JewelOfChaos], 0),
                new("Cherry Blossom Play-Box", 0.20, [CherryBlossomPlayBox], 0),
            ]),
    ];

    /// <summary>
    /// Adds the monster definitions which don't exist yet.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The number of added monsters.</returns>
    internal static int AddMissing(IContext context, GameConfiguration gameConfiguration)
    {
        var added = 0;
        foreach (var eventMonster in All)
        {
            if (gameConfiguration.Monsters.Any(m => m.Number == eventMonster.Number))
            {
                continue;
            }

            var values = eventMonster.Values;
            var monster = context.CreateNew<MonsterDefinition>();
            gameConfiguration.Monsters.Add(monster);
            monster.Number = eventMonster.Number;
            monster.Designation = eventMonster.Name;
            monster.MoveRange = values.MoveRange;
            monster.AttackRange = values.AttackRange;
            monster.ViewRange = values.ViewRange;
            monster.MoveDelay = TimeSpan.FromMilliseconds(400);
            monster.AttackDelay = TimeSpan.FromMilliseconds(values.AttackDelayMilliseconds);
            monster.RespawnDelay = TimeSpan.FromSeconds(10);
            monster.Attribute = FireAttribute;
            monster.NumberOfMaximumItemDrops = 1;
            monster.AddAttributes(
                new Dictionary<AttributeDefinition, float>
                {
                    { Stats.Level, values.Level },
                    { Stats.MaximumHealth, values.Health },
                    { Stats.MinimumPhysBaseDmg, values.MinimumDamage },
                    { Stats.MaximumPhysBaseDmg, values.MaximumDamage },
                    { Stats.DefenseBase, values.Defense },
                    { Stats.AttackRatePvm, values.AttackRate },
                    { Stats.DefenseRatePvm, values.DefenseRate },
                },
                context,
                gameConfiguration);
            monster.SetGuid(monster.Number);
            added++;
        }

        return added;
    }

    /// <summary>
    /// Replaces the drops of the monsters by their drop tables: old drop groups (if any) are deleted.
    /// Running it again gives the same result.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The number of monsters which got their drops.</returns>
    internal static async ValueTask<int> ReplaceDropsAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var eventMonster in All)
        {
            if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == eventMonster.Number) is not { } monster)
            {
                continue;
            }

            foreach (var group in monster.DropItemGroups.ToList())
            {
                monster.DropItemGroups.Remove(group);
                gameConfiguration.DropItemGroups.Remove(group);
                await context.DeleteAsync(group).ConfigureAwait(false);
            }
        }

        return AddMissingDrops(context, gameConfiguration);
    }

    /// <summary>
    /// Adds the drop tables to the monsters which have no drops of their own yet.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The number of monsters which got their drops.</returns>
    internal static int AddMissingDrops(IContext context, GameConfiguration gameConfiguration)
    {
        var added = 0;
        foreach (var eventMonster in All)
        {
            if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == eventMonster.Number) is not { } monster
                || monster.DropItemGroups.Count > 0)
            {
                continue;
            }

            monster.NumberOfMaximumItemDrops = 1;
            foreach (var drop in eventMonster.Drops)
            {
                var group = context.CreateNew<DropItemGroup>();
                group.Description = $"{eventMonster.Name}: {drop.Name}";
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

            added++;
        }

        return added;
    }

    private static List<EventMonsterDrop> CreateGhostDrops()
    {
        var drops = new List<EventMonsterDrop>
        {
            new("Jewel", 0.20, [JewelOfBless, JewelOfSoul, JewelOfLife, JewelOfChaos, JewelOfCreation, Gemstone], 0),
            new("Cherry Blossom Play-Box", 0.10, [CherryBlossomPlayBox], 0),
            new("Pink Chocolate Box", 0.12, [(14, 32)], 0),
            new("Blood Castle, Devil Square or Kalima Ticket (1 use)", 0.10, [(13, 46), (13, 47), (13, 48)], 0),
            new("Jewel of Harmony", 0.08, [JewelOfHarmony], 0),
            new("Blue Chocolate Box", 0.07, [(14, 34)], 0),
            new("Silver Box", 0.05, [(14, 124)], 0),
            new("Golden Box", 0.01, [(14, 123)], 0),
            new("Packed Jewel of Bless, Soul or Life (x10)", 0.01, [(12, 30), (12, 31), (12, 136)], 0),
            new("Packed Gemstone (x10)", 0.01, [(12, 139)], 0),
        };

        // The fruit kind is its item level (0 = Strength ... 4 = Command); 25% in total, equally likely.
        for (byte kind = 0; kind < 5; kind++)
        {
            drops.Add(new($"Fruit (kind {kind})", 0.05, [(13, 15)], kind));
        }

        return drops;
    }

    /// <summary>
    /// One event monster: its number, name, values and drop table.
    /// </summary>
    /// <param name="Number">The monster number.</param>
    /// <param name="Name">The monster name.</param>
    /// <param name="Values">The values.</param>
    /// <param name="Drops">The drop table; the chances add up to 100%, so every kill drops exactly one item.</param>
    internal readonly record struct EventMonster(short Number, string Name, EventMonsterValues Values, IReadOnlyList<EventMonsterDrop> Drops);

    /// <summary>
    /// The values of an event monster, as stored in the database.
    /// </summary>
    /// <param name="Level">The level.</param>
    /// <param name="Health">The maximum health.</param>
    /// <param name="MinimumDamage">The minimum physical damage.</param>
    /// <param name="MaximumDamage">The maximum physical damage.</param>
    /// <param name="Defense">The defense.</param>
    /// <param name="AttackRate">The attack rate.</param>
    /// <param name="DefenseRate">The defense rate.</param>
    /// <param name="AttackRange">The attack range in fields.</param>
    /// <param name="AttackDelayMilliseconds">The time between two hits.</param>
    /// <param name="MoveRange">The move range in fields.</param>
    /// <param name="ViewRange">The view range in fields.</param>
    internal readonly record struct EventMonsterValues(int Level, int Health, int MinimumDamage, int MaximumDamage, int Defense, int AttackRate, int DefenseRate, byte AttackRange, int AttackDelayMilliseconds, byte MoveRange, short ViewRange);

    /// <summary>
    /// One entry of the drop table of an event monster.
    /// </summary>
    /// <param name="Name">The name.</param>
    /// <param name="Chance">The chance of a kill to drop it.</param>
    /// <param name="Items">The possible items (group, number); one of them drops, equally likely.</param>
    /// <param name="ItemLevel">The item level.</param>
    internal readonly record struct EventMonsterDrop(string Name, double Chance, IReadOnlyList<(byte Group, short Number)> Items, byte ItemLevel);
}
