// <copyright file="QuestSetGenerator.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Generation;

using MUnique.OpenMU.QuestContent.Catalog;

/// <summary>
/// Generates the quests of all resets. The same input always gives the same quests.
/// </summary>
/// <remarks>
/// Kill counts and stat points are not set here: the server works them out from the position of a quest in the set of
/// the player's reset, so the stored values are placeholders.
/// </remarks>
public static class QuestSetGenerator
{
    private const int ChainGroup = 100;
    private const int BonusGroup = 101;
    private const int QuestsPerBlock = 10;

    // Every class can teleport to Devias from this level on.
    private const int FirstQuestLevel = 20;

    // Monsters which spawn less often would make players queue for them.
    private const int MinimumSpawns = 5;

    private const int FreeLevels = 10;

    // The third quest of the first five maps of every set gives free levels; Tarkan has two blocks, of which a set has one.
    private static readonly int[] LevelRewardBlocks = [0, 1, 2, 3, 5, 7];

    // The monsters of a Kalima by their rank in level, for the nine chain quests; rank 7 is the boss.
    private static readonly int[] KalimaTargets = [0, 1, 2, 3, 4, 5, 6, 5, 6, 7];

    private static readonly (string[] Fifth, string Tenth)[] ItemTiers =
    [
        (["JewelOfBless"], "BoxOfKundun1"),
        (["JewelOfSoul"], "BoxOfKundun2"),
        (["JewelOfBless", "JewelOfSoul"], "BoxOfKundun3"),
        (["JewelOfLife"], "BoxOfKundun4"),
        (["JewelOfCreation", "JewelOfChaos"], "BoxOfKundun5"),
    ];

    /// <summary>
    /// Generates all quests.
    /// </summary>
    /// <param name="catalog">The monsters and maps.</param>
    /// <returns>The quests, ordered by their numbers.</returns>
    public static IReadOnlyList<QuestSpec> Generate(GameCatalog catalog)
    {
        var quests = new List<QuestSpec>();
        for (var blockIndex = 0; blockIndex < QuestBlocks.All.Count; blockIndex++)
        {
            var block = QuestBlocks.All[blockIndex];
            var targets = PickTargets(catalog, block);
            for (var slot = 0; slot < QuestsPerBlock; slot++)
            {
                quests.Add(CreateQuest(blockIndex, slot, block, targets[slot]));
            }
        }

        return quests;
    }

    private static IReadOnlyList<MonsterInfo> PickTargets(GameCatalog catalog, QuestBlock block)
    {
        var monsters = catalog.Monsters.ToDictionary(m => m.Number);
        var found = catalog.Spawns
            .Where(s => block.Maps.Contains(s.Map) && monsters.TryGetValue(s.Monster, out var m) && m.Level > 0 && m.Health > 0)
            .GroupBy(s => s.Monster)
            .Select(g => (Monster: monsters[g.Key], Spawns: g.Sum(s => s.Quantity)))
            .OrderBy(x => x.Monster.Level)
            .ThenBy(x => x.Monster.Number)
            .ToList();
        if (block.IsKalima)
        {
            return KalimaTargets.Select(rank => found[rank].Monster).ToList();
        }

        var usable = found
            .Where(x => x.Spawns >= MinimumSpawns && x.Monster.Level <= block.MaximumMonsterLevel)
            .Select(x => x.Monster)
            .ToList();
        var count = usable.Count;
        if (count >= QuestsPerBlock)
        {
            return usable.Skip(count - QuestsPerBlock).ToList();
        }

        // With more than five monsters the weakest are asked for once and the rest twice in a row.
        if (count > QuestsPerBlock / 2)
        {
            var once = (2 * count) - QuestsPerBlock;
            return usable.SelectMany((m, i) => i < once ? [m] : new[] { m, m }).ToList();
        }

        return Enumerable.Range(0, QuestsPerBlock).Select(i => usable[i * count / QuestsPerBlock]).ToList();
    }

    private static QuestSpec CreateQuest(int blockIndex, int slot, QuestBlock block, MonsterInfo target)
    {
        var index = (blockIndex * QuestsPerBlock) + slot;
        var isBonus = block.IsKalima && slot == QuestsPerBlock - 1;
        var rewards = new List<RewardSpec> { new("Money", block.Money, null, false) };
        if (!isBonus)
        {
            rewards.Add(new RewardSpec("LevelUpPoints", 0, null, false));
        }

        if (slot == 2 && LevelRewardBlocks.Contains(blockIndex))
        {
            rewards.Add(new RewardSpec("Levels", FreeLevels, null, false));
        }

        var (jewels, box) = ItemTiers[block.Tier - 1];
        if (slot == 4)
        {
            rewards.AddRange(jewels.Select(jewel => new RewardSpec("Item", 1, jewel, true)));
        }

        if (slot == QuestsPerBlock - 1)
        {
            rewards.Add(new RewardSpec("Item", 1, box, true));
        }

        return new QuestSpec(
            $"b{blockIndex:00}-{slot + 1:00}",
            isBonus ? BonusGroup : ChainGroup,
            (3 * index) + 1,
            block.Name,
            isBonus ? $"Bonus: {target.Name}" : target.Name,
            FirstQuestLevel,
            0,
            block.MinimumResets,
            block.MaximumResets,
            index > 0 && !isBonus,
            0,
            0,
            [new KillSpec(target.Number, 1, block.Name)],
            [],
            rewards);
    }
}
