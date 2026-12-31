// <copyright file="GoldenInvasionDrops.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// The drops of the Golden Soldier, Golden Vepar and Golden Wheel: a Box of Kundun (50 %) or one of two amounts of Zen (25 % each).
/// </summary>
internal static class GoldenInvasionDrops
{
    private const byte BoxGroup = 14;
    private const short BoxNumber = 11;

    private static readonly (short Monster, byte BoxPlus, byte LargeZen, byte SmallZen)[] Drops =
    [
        (54, 1, 50, 5), // Golden Soldier: 500000 or 50000 Zen
        (81, 2, 100, 10), // Golden Vepar: 1000000 or 100000 Zen
        (83, 3, 150, 15), // Golden Wheel: 1500000 or 150000 Zen
    ];

    /// <summary>
    /// Adds the drops to the monsters which don't have own drops yet.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void AddMissing(IContext context, GameConfiguration gameConfiguration)
    {
        var box = gameConfiguration.Items.FirstOrDefault(item => item.Group == BoxGroup && item.Number == BoxNumber);
        if (box is null)
        {
            return;
        }

        foreach (var (number, boxPlus, largeZen, smallZen) in Drops)
        {
            if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == number) is not { } monster
                || monster.DropItemGroups.Count > 0)
            {
                continue;
            }

            var boxDrop = AddGroup(context, gameConfiguration, monster, $"Box of Kundun +{boxPlus}", 0.5);
            boxDrop.ItemLevel = (byte)(7 + boxPlus);
            boxDrop.PossibleItems.Add(box);

            AddZen(context, gameConfiguration, monster, largeZen);
            AddZen(context, gameConfiguration, monster, smallZen);
        }
    }

    private static void AddZen(IContext context, GameConfiguration gameConfiguration, MonsterDefinition monster, byte tenThousands)
    {
        var zen = AddGroup(context, gameConfiguration, monster, $"{tenThousands * 10_000} Zen", 0.25);
        zen.ItemType = SpecialItemType.MoneyTenThousands;
        zen.ItemLevel = tenThousands;
    }

    private static DropItemGroup AddGroup(IContext context, GameConfiguration gameConfiguration, MonsterDefinition monster, string name, double chance)
    {
        var group = context.CreateNew<DropItemGroup>();
        group.Description = $"{monster.Designation}: {name}";
        group.Chance = chance;
        group.Monster = monster;
        monster.DropItemGroups.Add(group);
        gameConfiguration.DropItemGroups.Add(group);
        return group;
    }
}
