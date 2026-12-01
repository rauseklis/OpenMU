// <copyright file="CherryPlayBoxBonusSources.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// Makes the Cherry Blossom Play-Box a small bonus of every ordinary monster of level 20 or higher, on every map
/// (like the other bonuses of <see cref="BonusLevelSources"/>). The chance of the group (0.05%) is the chance of a
/// world without its own per-bonus chances; a world can override it with the bonus level
/// <see cref="BonusLevel"/> in its small bonus level chances (Inferno 500x: 0.10%, see <see cref="InfernoChance"/>).
/// Monsters with their own complete drop table (the event monsters) don't get bonuses at all.
/// </summary>
public sealed class CherryPlayBoxBonusSources(IContext context, GameConfiguration configuration) : InitializerBase(context, configuration)
{
    /// <summary>
    /// The bonus level of the Play-Box in the per-world small bonus level chances (the Box of Luck bonuses use 1 to 7).
    /// </summary>
    public const byte BonusLevel = 0;

    /// <summary>
    /// The chance per kill on worlds without an own chance (Ember 5x).
    /// </summary>
    public const double DefaultChance = 0.0005;

    /// <summary>
    /// The chance per kill on Inferno 500x (game server 0).
    /// </summary>
    public const double InfernoChance = 0.001;

    /// <summary>
    /// The lowest monster level which drops the Play-Box.
    /// </summary>
    public const byte MinimumMonsterLevel = 20;

    private const byte PlayBoxGroup = 14;
    private const short PlayBoxNumber = 84;

    private static readonly SpawnTrigger[] EligibleTriggers =
    [
        SpawnTrigger.Automatic,
        SpawnTrigger.AutomaticDuringEvent,
        SpawnTrigger.OnceAtEventStart,
        SpawnTrigger.AutomaticDuringWave,
    ];

    /// <summary>
    /// Sets the per-world chance of the Play-Box bonus in the small bonus level chances text of a world,
    /// keeping all other entries. An existing Play-Box entry is replaced.
    /// </summary>
    /// <param name="chances">The current text, e.g. "1=0.0033,5=0.03"; null or empty for none.</param>
    /// <param name="chance">The chance of the Play-Box.</param>
    /// <returns>The new text.</returns>
    public static string SetPlayBoxChance(string? chances, double chance)
    {
        var entries = (chances ?? string.Empty)
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(entry => entry.Split('=', StringSplitOptions.TrimEntries)[0] != BonusLevel.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .ToList();
        entries.Add(FormattableString.Invariant($"{BonusLevel}={chance}"));
        return string.Join(",", entries);
    }

    /// <inheritdoc />
    public override void Initialize()
    {
        var playBox = this.GameConfiguration.Items.Single(item => item.Group == PlayBoxGroup && item.Number == PlayBoxNumber);
        this.RemoveOldSources();

        var mapsByMonster = new SortedDictionary<short, (MonsterDefinition Monster, List<GameMapDefinition> Maps)>();
        foreach (var map in this.GameConfiguration.Maps.Where(map => map.BattleZone is null).OrderBy(map => map.Number))
        {
            foreach (var monster in map.MonsterSpawns.Where(IsEligibleSpawn).Select(spawn => spawn.MonsterDefinition!).Distinct())
            {
                if (!mapsByMonster.TryGetValue(monster.Number, out var entry))
                {
                    entry = (monster, []);
                    mapsByMonster.Add(monster.Number, entry);
                }

                entry.Maps.Add(map);
            }
        }

        foreach (var (monster, maps) in mapsByMonster.Values.Where(entry => GetLevel(entry.Monster) >= MinimumMonsterLevel))
        {
            var group = this.Context.CreateNew<DropItemGroup>();
            group.Description = $"Cherry Blossom Play-Box / level {MinimumMonsterLevel}+ / {monster.Designation}";
            group.ItemType = SpecialItemType.SmallBonus;
            group.ItemLevel = BonusLevel;
            group.Chance = DefaultChance;
            group.Monster = monster;
            group.MinimumMonsterLevel = MinimumMonsterLevel;
            group.PossibleItems.Add(playBox);
            this.GameConfiguration.DropItemGroups.Add(group);
            foreach (var map in maps)
            {
                map.DropItemGroups.Add(group);
            }
        }
    }

    private static bool IsEligibleSpawn(MonsterSpawnArea spawn) =>
        spawn.Quantity > 0
        && EligibleTriggers.Contains(spawn.SpawnTrigger)
        && spawn.MonsterDefinition is { ObjectKind: NpcObjectKind.Monster, NumberOfMaximumItemDrops: > 0 } monster
        && monster.Attributes.Any(attribute => attribute.AttributeDefinition == Stats.Level)
        && !monster.DropItemGroups.Any(group => group.ItemType != SpecialItemType.SmallBonus && group.Chance >= 1);

    private static float GetLevel(MonsterDefinition monster) =>
        monster.Attributes.First(attribute => attribute.AttributeDefinition == Stats.Level).Value;

    private void RemoveOldSources()
    {
        var old = this.GameConfiguration.DropItemGroups.Where(group => group.ItemType == SpecialItemType.SmallBonus
            && group.PossibleItems.Count == 1
            && group.PossibleItems.Single() is { Group: PlayBoxGroup, Number: PlayBoxNumber }).ToArray();
        foreach (var group in old)
        {
            foreach (var map in this.GameConfiguration.Maps)
            {
                map.DropItemGroups.Remove(group);
            }

            foreach (var monster in this.GameConfiguration.Monsters)
            {
                monster.DropItemGroups.Remove(group);
            }

            this.GameConfiguration.DropItemGroups.Remove(group);
        }
    }
}
