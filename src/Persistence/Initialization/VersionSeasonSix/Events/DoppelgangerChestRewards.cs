// <copyright file="DoppelgangerChestRewards.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Events;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;

/// <summary>
/// The drop tables of the two doppelganger reward chests. The chances of a chest add up to 100%,
/// so every drop of a chest is exactly one of its rewards.
/// </summary>
/// <remarks>
/// The interim chest (Compensation Box) drops one reward, the final chest (Golden Compensation Box) five.
/// </remarks>
internal static class DoppelgangerChestRewards
{
    /// <summary>
    /// The number of drops of the interim chest.
    /// </summary>
    internal const int InterimChestDropCount = 1;

    /// <summary>
    /// The number of drops of the final chest.
    /// </summary>
    internal const int FinalChestDropCount = 5;

    private const byte BoxGroup = 14;
    private const short BoxOfLuckNumber = 11;
    private const short PlayBoxNumber = 84;
    private const short GoldenBoxNumber = 123;
    private const short SilverBoxNumber = 124;

    private const byte StarOfSacredBirthLevel = 1;
    private const byte FirecrackerLevel = 2;
    private const byte BoxOfHeavenLevel = 7;
    private const byte BoxOfKundunPlusOneLevel = 8;
    private const byte BoxOfKundunPlusTwoLevel = 9;
    private const byte BoxOfKundunPlusThreeLevel = 10;

    /// <summary>
    /// Jewel of Chaos, Bless, Soul, Life and Creation, with an equal chance.
    /// </summary>
    private static readonly (byte Group, short Number)[] Jewels = [(12, 15), (14, 13), (14, 14), (14, 16), (14, 22)];

    /// <summary>
    /// Gets the rewards of the interim chest (Compensation Box).
    /// </summary>
    internal static IReadOnlyList<DoppelgangerChestReward> InterimChestRewards { get; } =
    [
        BoxOfLuck("Box of Heaven", 0.30, BoxOfHeavenLevel),
        BoxOfLuck("Firecracker", 0.25, FirecrackerLevel),
        BoxOfLuck("Star of Sacred Birth", 0.20, StarOfSacredBirthLevel),
        new("Jewel", 0.20, 0, Jewels),
        Box("Cherry Blossom Play-Box", 0.05, PlayBoxNumber),
    ];

    /// <summary>
    /// Gets the rewards of each drop of the final chest (Golden Compensation Box).
    /// </summary>
    internal static IReadOnlyList<DoppelgangerChestReward> FinalChestRewards { get; } =
    [
        new("Jewel", 0.46, 0, Jewels),
        BoxOfLuck("Box of Kundun +1", 0.0833, BoxOfKundunPlusOneLevel),
        BoxOfLuck("Box of Kundun +2", 0.0833, BoxOfKundunPlusTwoLevel),
        BoxOfLuck("Box of Kundun +3", 0.0834, BoxOfKundunPlusThreeLevel),
        BoxOfLuck("Box of Heaven", 0.20, BoxOfHeavenLevel),
        Box("Cherry Blossom Play-Box", 0.05, PlayBoxNumber),
        Box("Silver Box", 0.03, SilverBoxNumber),
        Box("Golden Box", 0.01, GoldenBoxNumber),
    ];

    /// <summary>
    /// Adds the rewards to the reward chests which are destructible and have no drop groups yet.
    /// A new database calls it at the very end, because the bonus steps of the initialization remove
    /// Box of Luck levels and the Play-Box from the drop groups which exist before them.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void AddMissing(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var (chest, rewards, dropCount) in GetChests(gameConfiguration))
        {
            if (chest.DropItemGroups.Count == 0)
            {
                Add(context, gameConfiguration, chest, rewards, dropCount);
            }
        }
    }

    /// <summary>
    /// Removes all drop groups of the reward chests which are destructible, and adds the drop groups of the rewards.
    /// Running it again gives the same result.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The task.</returns>
    internal static async ValueTask ReplaceAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var (chest, rewards, dropCount) in GetChests(gameConfiguration))
        {
            var oldGroups = chest.DropItemGroups.Union(gameConfiguration.DropItemGroups.Where(group => group.Monster == chest)).ToList();
            foreach (var group in oldGroups)
            {
                chest.DropItemGroups.Remove(group);
                gameConfiguration.DropItemGroups.Remove(group);
                group.PossibleItems.Clear();
                await context.DeleteAsync(group).ConfigureAwait(false);
            }

            Add(context, gameConfiguration, chest, rewards, dropCount);
        }
    }

    private static IEnumerable<(MonsterDefinition Chest, IReadOnlyList<DoppelgangerChestReward> Rewards, int DropCount)> GetChests(GameConfiguration gameConfiguration)
    {
        if (FindRewardChest(gameConfiguration, DoppelgangerMonsters.InterimRewardChestNumber) is { } interimChest)
        {
            yield return (interimChest, InterimChestRewards, InterimChestDropCount);
        }

        if (FindRewardChest(gameConfiguration, DoppelgangerMonsters.FinalRewardChestNumber) is { } finalChest)
        {
            yield return (finalChest, FinalChestRewards, FinalChestDropCount);
        }
    }

    /// <summary>
    /// Finds a chest which is configured as reward chest. A chest which isn't destructible yet gets its rewards
    /// when the doppelganger data is added.
    /// </summary>
    private static MonsterDefinition? FindRewardChest(GameConfiguration gameConfiguration, short number) =>
        gameConfiguration.Monsters.FirstOrDefault(monster => monster.Number == number && monster.ObjectKind == NpcObjectKind.Destructible);

    private static void Add(IContext context, GameConfiguration gameConfiguration, MonsterDefinition chest, IReadOnlyList<DoppelgangerChestReward> rewards, int dropCount)
    {
        chest.NumberOfMaximumItemDrops = dropCount;
        foreach (var reward in rewards)
        {
            AddDropGroup(context, gameConfiguration, chest, reward);
        }
    }

    private static DoppelgangerChestReward BoxOfLuck(string name, double chance, byte level) => new(name, chance, level, [(BoxGroup, BoxOfLuckNumber)]);

    private static DoppelgangerChestReward Box(string name, double chance, short number) => new(name, chance, 0, [(BoxGroup, number)]);

    private static void AddDropGroup(IContext context, GameConfiguration gameConfiguration, MonsterDefinition chest, DoppelgangerChestReward reward)
    {
        var group = context.CreateNew<DropItemGroup>();
        group.Description = $"{chest.Designation}: {reward.Name}";
        group.Chance = reward.Chance;
        group.ItemLevel = reward.ItemLevel;
        group.ItemType = SpecialItemType.None;
        group.Monster = chest;
        foreach (var (itemGroup, itemNumber) in reward.Items)
        {
            group.PossibleItems.Add(gameConfiguration.Items.First(item => item.Group == itemGroup && item.Number == itemNumber));
        }

        chest.DropItemGroups.Add(group);
        gameConfiguration.DropItemGroups.Add(group);
    }
}
