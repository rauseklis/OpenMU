// <copyright file="DeathKingMonsters.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The Death King (monster 55) and the Death Bone (monster 56) of the Death King invasion. They have no normal spawn.
/// Every kill drops exactly one thing: the Death King a Silver Box (85%) or Golden Box (15%), a Death Bone a
/// fruit (50%, any of the five kinds) or 100 Zen (50%).
/// </summary>
internal static class DeathKingMonsters
{
    /// <summary>The number of the Death King.</summary>
    internal const short DeathKingNumber = 55;

    /// <summary>The number of the Death Bone.</summary>
    internal const short DeathBoneNumber = 56;

    private const byte BoxGroup = 14;
    private const short SilverBoxNumber = 124;
    private const short GoldenBoxNumber = 123;
    private const byte FruitGroup = 13;
    private const short FruitNumber = 15;
    private const int FruitKinds = 5;
    private const double SilverBoxChance = 0.85;
    private const double GoldenBoxChance = 0.15;
    private const double FruitChance = 0.50;
    private const double ZenChance = 0.50;

    /// <summary>For a monster's own Zen drop group, the item level is the fixed amount of Zen.</summary>
    private const byte ZenAmount = 100;

    /// <summary>
    /// Adds the monster definitions with their drops, if they don't exist yet.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The number of added monsters.</returns>
    internal static int AddMissing(IContext context, GameConfiguration gameConfiguration)
    {
        var added = 0;
        if (gameConfiguration.Monsters.All(m => m.Number != DeathKingNumber))
        {
            var king = AddMonster(context, gameConfiguration, DeathKingNumber, "Death King", new(110, 500000, 650, 750, 600, 1300, 450));
            AddDrop(context, gameConfiguration, king, "Silver Box", SilverBoxChance, BoxGroup, SilverBoxNumber, 0);
            AddDrop(context, gameConfiguration, king, "Golden Box", GoldenBoxChance, BoxGroup, GoldenBoxNumber, 0);
            added++;
        }

        if (gameConfiguration.Monsters.All(m => m.Number != DeathBoneNumber))
        {
            var bone = AddMonster(context, gameConfiguration, DeathBoneNumber, "Death Bone", new(90, 50000, 400, 450, 300, 1000, 350));
            for (byte kind = 0; kind < FruitKinds; kind++)
            {
                AddDrop(context, gameConfiguration, bone, $"Fruit (kind {kind})", FruitChance / FruitKinds, FruitGroup, FruitNumber, kind);
            }

            var zen = CreateGroup(context, gameConfiguration, bone, "Zen", ZenChance);
            zen.ItemType = SpecialItemType.Money;
            zen.ItemLevel = ZenAmount;
            added++;
        }

        return added;
    }

    private static MonsterDefinition AddMonster(IContext context, GameConfiguration gameConfiguration, short number, string name, MonsterValues values)
    {
        var monster = context.CreateNew<MonsterDefinition>();
        gameConfiguration.Monsters.Add(monster);
        monster.Number = number;
        monster.Designation = name;
        monster.MoveRange = 3;
        monster.AttackRange = 1;
        monster.ViewRange = 7;
        monster.MoveDelay = TimeSpan.FromMilliseconds(400);
        monster.AttackDelay = TimeSpan.FromMilliseconds(2000);
        monster.RespawnDelay = TimeSpan.FromSeconds(10);
        monster.Attribute = 2;
        monster.NumberOfMaximumItemDrops = 1;
        var attributes = new Dictionary<AttributeDefinition, float>
        {
            { Stats.Level, values.Level },
            { Stats.MaximumHealth, values.Health },
            { Stats.MinimumPhysBaseDmg, values.MinimumDamage },
            { Stats.MaximumPhysBaseDmg, values.MaximumDamage },
            { Stats.DefenseBase, values.Defense },
            { Stats.AttackRatePvm, values.AttackRate },
            { Stats.DefenseRatePvm, values.DefenseRate },
        };
        monster.AddAttributes(attributes, context, gameConfiguration);
        monster.SetGuid(monster.Number);
        return monster;
    }

    private static DropItemGroup CreateGroup(IContext context, GameConfiguration gameConfiguration, MonsterDefinition monster, string name, double chance)
    {
        var group = context.CreateNew<DropItemGroup>();
        group.Description = $"{monster.Designation}: {name}";
        group.Chance = chance;
        group.ItemType = SpecialItemType.None;
        group.Monster = monster;
        monster.DropItemGroups.Add(group);
        gameConfiguration.DropItemGroups.Add(group);
        return group;
    }

    private static void AddDrop(IContext context, GameConfiguration gameConfiguration, MonsterDefinition monster, string name, double chance, byte itemGroup, short itemNumber, byte itemLevel)
    {
        var group = CreateGroup(context, gameConfiguration, monster, name, chance);
        group.ItemLevel = itemLevel;
        group.PossibleItems.Add(gameConfiguration.Items.First(item => item.Group == itemGroup && item.Number == itemNumber));
    }

    private readonly record struct MonsterValues(int Level, int Health, int MinimumDamage, int MaximumDamage, int Defense, int AttackRate, int DefenseRate);
}
