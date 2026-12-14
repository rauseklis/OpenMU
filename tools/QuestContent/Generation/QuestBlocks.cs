// <copyright file="QuestBlocks.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Generation;

/// <summary>
/// Ten quests on one map, offered from one reset to another.
/// </summary>
/// <param name="Name">The map name which players see.</param>
/// <param name="Maps">The map numbers.</param>
/// <param name="MinimumResets">The first reset which offers the block.</param>
/// <param name="MaximumResets">The last reset which offers the block.</param>
/// <param name="Money">The Zen of each quest.</param>
/// <param name="Tier">The tier of the item rewards, 1 to 5.</param>
/// <param name="MaximumMonsterLevel">Only monsters up to this level are targets.</param>
/// <param name="IsKalima">Whether the tenth quest is the bonus boss.</param>
public record QuestBlock(
    string Name,
    short[] Maps,
    int MinimumResets,
    int MaximumResets,
    int Money,
    int Tier,
    int MaximumMonsterLevel = int.MaxValue,
    bool IsKalima = false);

/// <summary>
/// All blocks, in the order in which they're done inside a set. The position of a block decides the numbers of its
/// quests, so blocks must not be moved once players have progress; the game client knows the same order.
/// </summary>
public static class QuestBlocks
{
    private const int Always = 50;

    /// <summary>
    /// Gets the blocks.
    /// </summary>
    public static IReadOnlyList<QuestBlock> All { get; } =
    [
        new("Devias", [2], 0, Always, 100_000, 1),
        new("Dungeon", [1], 0, Always, 150_000, 1),
        new("Atlans", [7], 0, Always, 250_000, 2),
        new("Lost Tower", [4], 0, Always, 300_000, 2),
        new("Kalima 1", [24], 0, 0, 150_000, 1, IsKalima: true),
        new("Tarkan", [8], 0, 0, 600_000, 3, 80),
        new("Kalima 2", [25], 1, 1, 300_000, 2, IsKalima: true),
        new("Tarkan", [8], 1, Always, 600_000, 3),
        new("Kalima 3", [26], 2, 2, 600_000, 3, IsKalima: true),
        new("Kalima 4", [27], 3, 3, 900_000, 3, IsKalima: true),
        new("Icarus", [10], 2, 3, 900_000, 3, 86),
        new("Kalima 5", [28], 4, 4, 1_200_000, 4, IsKalima: true),
        new("Icarus", [10], 4, Always, 900_000, 3),
        new("Kalima 6", [29], 5, 5, 2_000_000, 4, IsKalima: true),
        new("Aida", [33], 5, 5, 1_200_000, 4, 98),
        new("Kalima 7", [36], 6, Always, 3_000_000, 5, IsKalima: true),
        new("Aida", [33], 6, Always, 1_200_000, 4),
        new("Kanturu", [37], 7, Always, 1_600_000, 4),
        new("Kanturu Relics", [38], 8, Always, 2_000_000, 4),
        new("Karutan", [80, 81], 9, Always, 2_500_000, 5),
        new("Swamp of Calmness", [56], 10, Always, 3_000_000, 5),
        new("Vulcanus", [63], 20, Always, 4_000_000, 5),
        new("LaCleon", [57], 20, Always, 5_000_000, 5),
    ];
}
