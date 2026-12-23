// <copyright file="WhiteRabbitMonster.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The White Rabbit (monster 413, the Moon Rabbit of the client) for the White Rabbit invasion. It has no normal spawn.
/// Every kill drops exactly one item: a Jewel of Bless, Soul or Chaos or a Cherry Blossom Play-Box, equally likely.
/// </summary>
internal static class WhiteRabbitMonster
{
    /// <summary>The number of the White Rabbit monster.</summary>
    internal const short Number = 413;

    private const double DropChance = 0.25;

    /// <summary>
    /// Gets the drop table (name, item group, item number). Each entry has the same chance; together 100%.
    /// </summary>
    internal static IReadOnlyList<(string Name, byte Group, short Number)> Drops { get; } =
    [
        ("Jewel of Bless", 14, 13),
        ("Jewel of Soul", 14, 14),
        ("Jewel of Chaos", 12, 15),
        ("Cherry Blossom Play-Box", 14, 84),
    ];

    /// <summary>
    /// Adds the White Rabbit monster definition and its drops, if it doesn't exist yet.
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
        monster.Designation = "White Rabbit";
        monster.MoveRange = 3;
        monster.AttackRange = 1;
        monster.ViewRange = 5;
        monster.MoveDelay = TimeSpan.FromMilliseconds(400);
        monster.AttackDelay = TimeSpan.FromMilliseconds(2000);
        monster.RespawnDelay = TimeSpan.FromSeconds(10);
        monster.Attribute = 2;
        monster.NumberOfMaximumItemDrops = 1;
        var attributes = new Dictionary<AttributeDefinition, float>
        {
            { Stats.Level, 60 },
            { Stats.MaximumHealth, 10000 },
            { Stats.MinimumPhysBaseDmg, 80 },
            { Stats.MaximumPhysBaseDmg, 100 },
            { Stats.DefenseBase, 100 },
            { Stats.AttackRatePvm, 300 },
            { Stats.DefenseRatePvm, 100 },
        };
        monster.AddAttributes(attributes, context, gameConfiguration);
        monster.SetGuid(monster.Number);

        foreach (var (name, itemGroup, itemNumber) in Drops)
        {
            var group = context.CreateNew<DropItemGroup>();
            group.Description = $"{monster.Designation}: {name}";
            group.Chance = DropChance;
            group.ItemType = SpecialItemType.None;
            group.Monster = monster;
            group.PossibleItems.Add(gameConfiguration.Items.First(item => item.Group == itemGroup && item.Number == itemNumber));
            monster.DropItemGroups.Add(group);
            gameConfiguration.DropItemGroups.Add(group);
        }

        return true;
    }
}
