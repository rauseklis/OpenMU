// <copyright file="DefaultDropGenerator.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using MUnique.OpenMU.GameLogic.Premium;
using Nito.AsyncEx;

/// <summary>
/// The default drop generator.
/// </summary>
public class DefaultDropGenerator : IDropGenerator
{
    /// <summary>
    /// The amount of money which is dropped at least, and added to the gained experience.
    /// </summary>
    private const int BaseMoneyDrop = 7;
    private const int DropLevelMaxGap = 12;
    private const int SkillDropChancePercent = 50;

    // Own drop chances adding up to 100% (a tiny tolerance for the rounding of 0.9 + 0.1).
    private const double CompleteDropTableChance = 1.0 - 1e-9;

    private const short GoldenCherryBlossomBranchNumber = 90;

    private const int MaximumGoldenBranchesPerBox = 5;

    private const byte DefaultMaxItemOptionLevelDrop = 3;
    private const byte MinItemOptionLevelDrop = 1;
    private const byte MaxItemOptionLevelDrop = 4;

    private const byte PotionGroup = 14;
    private const short FirstHealingOrManaPotionNumber = 0; // the apple is number 0
    private const short LastHealingOrManaPotionNumber = 6;
    private const short FirstShieldOrComplexPotionNumber = 35;
    private const short LastShieldOrComplexPotionNumber = 40;

    /// <summary>
    /// A re-usable list of drop item groups.
    /// </summary>
    private readonly List<DropItemGroup> _chanceDropGroups = new(64);
    private readonly List<DropItemGroup> _guaranteedDropGroups = new(16);
    private readonly List<DropItemGroup> _smallBonusDropGroups = new(16);

    private readonly AsyncLock _lock = new();
    private readonly IRandomizer _randomizer;
    private readonly bool _smallBonusDropsEnabled;
    private readonly double? _smallBonusDropChance;
    private readonly IReadOnlyDictionary<byte, double> _smallBonusLevelChances;
    private readonly double _zenExperienceScale;
    private readonly IList<ItemDefinition> _ancientItems;
    private readonly IList<ItemDefinition> _droppableItems;
    private readonly IList<ItemDefinition>?[] _droppableItemsPerMonsterLevel = new IList<ItemDefinition>?[byte.MaxValue + 1];
    private readonly IList<ItemDefinition>?[] _droppableSocketItemsPerMonsterLevel = new IList<ItemDefinition>?[byte.MaxValue + 1];

    private readonly byte _maxItemOptionLevelDrop;
    private readonly byte _excellentItemDropLevelDelta;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultDropGenerator" /> class.
    /// </summary>
    /// <param name="config">The configuration.</param>
    /// <param name="randomizer">The randomizer.</param>
    /// <param name="smallBonusDropsEnabled">Whether this server enables configured small-bonus drops.</param>
    /// <param name="smallBonusDropChance">An optional combined bonus chance, shared equally by eligible groups.</param>
    /// <param name="smallBonusLevelChances">Optional per-bonus chances of this server, see <see cref="ParseSmallBonusLevelChances"/>. Ignored when <paramref name="smallBonusDropChance"/> is set.</param>
    /// <param name="zenExperienceScale">Scales the experience part of dropped zen (1 = unchanged).</param>
    public DefaultDropGenerator(GameConfiguration config, IRandomizer randomizer, bool smallBonusDropsEnabled = false, double? smallBonusDropChance = null, string? smallBonusLevelChances = null, double zenExperienceScale = 1)
    {
        if (!double.IsFinite(zenExperienceScale) || zenExperienceScale < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(zenExperienceScale));
        }

        this._zenExperienceScale = zenExperienceScale;
        if (smallBonusDropChance is { } chance && (!double.IsFinite(chance) || chance is < 0 or > 1))
        {
            throw new ArgumentOutOfRangeException(nameof(smallBonusDropChance));
        }

        this._smallBonusLevelChances = ParseSmallBonusLevelChances(smallBonusLevelChances);

        this._excellentItemDropLevelDelta = config.ExcellentItemDropLevelDelta;
        this._randomizer = randomizer;
        this._smallBonusDropsEnabled = smallBonusDropsEnabled;
        this._smallBonusDropChance = smallBonusDropChance;
        this._maxItemOptionLevelDrop = IsValidOptionLevelDrop(config.MaximumItemOptionLevelDrop)
            ? config.MaximumItemOptionLevelDrop
            : DefaultMaxItemOptionLevelDrop;
        this._droppableItems = config.Items.Where(i => i.DropsFromMonsters).ToList();
        this._ancientItems = this._droppableItems.Where(
            i => i.PossibleItemSetGroups.Any(
                g => g.Options?.PossibleOptions.Any(
                    o => object.Equals(o.OptionType, ItemOptionTypes.AncientOption)) ?? false))
            .ToList();
    }

    /// <inheritdoc/>
    public async ValueTask<(IEnumerable<Item> Items, uint? Money)> GenerateItemDropsAsync(MonsterDefinition monster, int gainedExperience, Player player)
    {
        var character = player.SelectedCharacter;
        var map = player.CurrentMap?.Definition;
        if (map is null || character is null)
        {
            return ([], null);
        }

        using var l = await this._lock.LockAsync();
        this._guaranteedDropGroups.Clear();
        this._chanceDropGroups.Clear();

        this._smallBonusDropGroups.Clear();
        await this.CollectDropGroupsAsync(player, monster, map, character.DropItemGroups ?? []).ConfigureAwait(false);

        uint money = 0;
        var (droppedItems, moneyResult) = this.GenerateDrops(monster, gainedExperience, player.Attributes?[PremiumBuffStats.ItemDropBonus] ?? 0);
        if (moneyResult > 0)
        {
            money = moneyResult;
        }

        if (this.GenerateSmallBonusDrop(monster) is { } bonus)
        {
            droppedItems ??= new List<Item>();
            droppedItems.Add(bonus);
        }

        this._guaranteedDropGroups.Clear();
        this._chanceDropGroups.Clear();
        this._smallBonusDropGroups.Clear();
        return (droppedItems ?? Enumerable.Empty<Item>(), money > 0 ? money : null);
    }

    /// <inheritdoc/>
    public Item? GenerateItemDrop(DropItemGroup selectedGroup)
    {
        return this.GenerateItemDrop(selectedGroup, selectedGroup.PossibleItems);
    }

    /// <inheritdoc/>
    public (Item? Item, uint? Money, ItemDropEffect DropEffect) GenerateItemDrop(IEnumerable<DropItemGroup> groups)
    {
        var group = this.SelectRandomGroup(groups.OrderBy(group => group.Chance), 1.0);
        if (group is null)
        {
            return (null, null, ItemDropEffect.Undefined);
        }

        var dropEffect = ItemDropEffect.Undefined;
        if (group is ItemDropItemGroup itemDropItemGroup)
        {
            dropEffect = itemDropItemGroup.DropEffect;

            if (group.ItemType == SpecialItemType.Money)
            {
                return (null, (uint)itemDropItemGroup.MoneyAmount, dropEffect);
            }
        }

        return (this.GenerateItemDrop(group), null, dropEffect);
    }

    /// <summary>
    /// Gets a random item.
    /// </summary>
    /// <param name="monsterLevel">The monster level.</param>
    /// <param name="isSocketItem">If set to <c>true</c>, it selects only socket items.</param>
    /// <returns>A random item.</returns>
    protected Item? GenerateRandomItem(int monsterLevel, bool isSocketItem)
    {
        var possible = this.GetPossibleList(monsterLevel, isSocketItem);
        var item = this.GenerateRandomItem(possible);
        if (item is null)
        {
            return null;
        }

        item.Level = GetDroppedItemLevel(item.Definition!, GetItemLevelByMonsterLevel(item.Definition!, monsterLevel));
        item.Durability = item.GetMaximumDurabilityOfOnePiece();
        return item;
    }

    /// <summary>
    /// Applies random options to the item.
    /// </summary>
    /// <param name="item">The item.</param>
    protected void ApplyRandomOptions(Item item)
    {
        foreach (var option in item.Definition!.PossibleItemOptions.Where(o =>
            o.AddsRandomly &&
            !o.PossibleOptions.Any(po => object.Equals(po.OptionType, ItemOptionTypes.Excellent))))
        {
            this.ApplyOption(item, option);
        }

        if (item.Definition.MaximumSockets > 0)
        {
            item.SocketCount = this._randomizer.NextInt(1, item.Definition.MaximumSockets + 1);
        }

        if (item.CanHaveSkill())
        {
            item.HasSkill = this._randomizer.NextRandomBool(SkillDropChancePercent);
        }
    }

    /// <summary>
    /// Gets a random excellent item.
    /// </summary>
    /// <param name="monsterLevel">The monster level, if it's a monster drop.</param>
    /// <param name="possibleItems">The possible items, if the drop is from an item box (e.g. box of kundun).</param>
    /// <returns>A random excellent item.</returns>
    protected Item? GenerateRandomExcellentItem(int monsterLevel = 0, ICollection<ItemDefinition>? possibleItems = null)
    {
        if (monsterLevel < this._excellentItemDropLevelDelta && possibleItems is null)
        {
            return null;
        }

        // Monsters never drop excellent rings or pendants. Boxes with a hand-picked item list (possibleItems) are left as configured.
        var possible = possibleItems ?? this.GetPossibleList(monsterLevel - this._excellentItemDropLevelDelta)
            ?.Where(definition => !ExcellentJewellery.IsExcellentRingOrPendant(definition))
            .ToList();
        var item = this.GenerateRandomItem(possible);
        if (item is null)
        {
            return null;
        }

        item.HasSkill = item.CanHaveSkill(); // every excellent item got skill

        this.AddRandomExcOptions(item);
        item.Durability = item.GetMaximumDurabilityOfOnePiece();
        return item;
    }

    /// <summary>
    /// Gets a random ancient item.
    /// </summary>
    /// <param name="possibleItems">An optional restricted item pool.</param>
    /// <param name="requiredSet">The required Ancient set, if configured.</param>
    /// <param name="bonusLevelTwoChance">The optional chance for the +10 Ancient stat bonus.</param>
    /// <returns>A random ancient item.</returns>
    protected Item? GenerateRandomAncient(ICollection<ItemDefinition>? possibleItems = null, ItemSetGroup? requiredSet = null, double? bonusLevelTwoChance = null)
    {
        var candidates = possibleItems ?? this._ancientItems;
        if (requiredSet is not null)
        {
            candidates = candidates.Where(definition => requiredSet.Items.Any(member => member.ItemDefinition == definition)).ToList();
        }

        var item = this.GenerateRandomItem(candidates);
        if (item is null)
        {
            return null;
        }

        item.HasSkill = item.CanHaveSkill(); // every ancient item got skill

        this.ApplyRandomAncientOption(item, requiredSet, bonusLevelTwoChance);
        item.Durability = item.GetMaximumDurabilityOfOnePiece();
        return item;
    }

    /// <summary>
    /// Gets the level a dropped item gets. Potions and the apple are never dropped with a level
    /// above +0, even though their definitions allow a maximum level of 1.
    /// </summary>
    /// <param name="itemDefinition">The item definition.</param>
    /// <param name="level">The level the drop rules came up with.</param>
    /// <returns>The level of the dropped item.</returns>
    private static byte GetDroppedItemLevel(ItemDefinition itemDefinition, byte level)
    {
        return IsPotionOrApple(itemDefinition) ? (byte)0 : level;
    }

    private static bool IsPotionOrApple(ItemDefinition itemDefinition)
    {
        return itemDefinition.Group == PotionGroup
            && itemDefinition.Number is (>= FirstHealingOrManaPotionNumber and <= LastHealingOrManaPotionNumber)
                or (>= FirstShieldOrComplexPotionNumber and <= LastShieldOrComplexPotionNumber);
    }

    private static byte GetItemLevelByMonsterLevel(ItemDefinition itemDefinition, int monsterLevel)
    {
        return Math.Min((byte)((monsterLevel - itemDefinition.DropLevel) / 3), itemDefinition.MaximumItemLevel);
    }

    private static async ValueTask<IEnumerable<DropItemGroup>> GetQuestItemGroupsAsync(Player player)
    {
        if (player.SelectedCharacter is not { } character)
        {
            return [];
        }

        if (player.Party is { } party)
        {
            return await party.GetQuestDropItemGroupsAsync(player).ConfigureAwait(false);
        }

        return character.GetQuestDropItemGroups();
    }

    private static bool IsStoryQuestItem(ItemDefinition item) => item is { IsQuestItem: true, Group: 14, Number: >= 200 and <= 359 };

    private static bool IsGroupRelevant(MonsterDefinition monsterDefinition, DropItemGroup group)
    {
        if (group.MinimumMonsterLevel.HasValue && monsterDefinition[Stats.Level] < group.MinimumMonsterLevel)
        {
            return false;
        }

        if (group.MaximumMonsterLevel.HasValue && monsterDefinition[Stats.Level] > group.MaximumMonsterLevel)
        {
            return false;
        }

        if (group.Monster is { } monster && !monster.Equals(monsterDefinition)
            && !(group.PossibleItems.Any(IsStoryQuestItem) && QuestMonsterFamily.IsSameFamily(monster, monsterDefinition)))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Determines whether the monster has a complete drop table of its own: drop groups with a chance below 100% each
    /// whose chances add up to at least 100%. Such a monster drops only from its own table (one of its groups is always
    /// chosen by its chance), without the drops of the map, the character, quests, money or the small bonuses.
    /// Example: the dark skeletons (Box of Heaven 90%, a chocolate box 10%).
    /// </summary>
    /// <param name="monster">The monster definition.</param>
    /// <returns><c>true</c> if the monster drops only from its own groups.</returns>
    public static bool HasCompleteOwnDropTable(MonsterDefinition monster)
    {
        if (monster.DropItemGroups is not { Count: > 0 } groups)
        {
            return false;
        }

        double total = 0;
        foreach (var group in groups)
        {
            if (group.Chance >= 1.0 || group.ItemType == SpecialItemType.SmallBonus)
            {
                return false;
            }

            total += group.Chance;
        }

        return total >= CompleteDropTableChance;
    }

    private static bool IsValidOptionLevelDrop(byte value)
        => value is >= MinItemOptionLevelDrop and <= MaxItemOptionLevelDrop;

    private static bool CanDropAtMonsterLevel(ItemDefinition itemDefinition, int monsterLevel)
    {
        if (itemDefinition.DropLevel > monsterLevel)
        {
            return false;
        }

        return itemDefinition.MaximumDropLevel is not { } maxDropLevel || monsterLevel <= maxDropLevel;
    }

    private (IList<Item>? Items, uint Money) GenerateDrops(MonsterDefinition monster, int gainedExperience, float premiumDropBonus = 0)
    {
        uint money = 0;
        List<Item>? droppedItems = null;
        var remainingDrops = monster.NumberOfMaximumItemDrops;

        // Guaranteed groups.
        foreach (var group in this._guaranteedDropGroups)
        {
            if (remainingDrops <= 0)
            {
                break;
            }

            var item = this.GenerateItemDropOrMoney(monster, group, gainedExperience, out var droppedMoney);
            if (item is not null)
            {
                droppedItems ??= new List<Item>(monster.NumberOfMaximumItemDrops);
                droppedItems.Add(item);
            }

            if (droppedMoney is not null)
            {
                money += droppedMoney.Value;
            }

            remainingDrops--;
        }

        // Chance based groups.
        if (remainingDrops > 0 && this._chanceDropGroups.Count > 0)
        {
            double totalChance = 0;
            foreach (var group in this._chanceDropGroups)
            {
                totalChance += PremiumDropChance.Weight(group, premiumDropBonus);
            }

            for (int i = 0; i < remainingDrops; i++)
            {
                var group = this.SelectRandomGroup(this._chanceDropGroups, totalChance, premiumDropBonus);
                if (group is null)
                {
                    continue;
                }

                var item = this.GenerateItemDropOrMoney(monster, group, gainedExperience, out var droppedMoney);
                if (item is not null)
                {
                    droppedItems ??= new List<Item>(monster.NumberOfMaximumItemDrops);
                    droppedItems.Add(item);
                }

                if (droppedMoney is not null)
                {
                    money += droppedMoney.Value;
                }
            }
        }

        return (droppedItems, money);
    }

    private async ValueTask CollectDropGroupsAsync(Player player, MonsterDefinition monster, GameMapDefinition map, IEnumerable<DropItemGroup> characterGroups)
    {
        if (monster.ObjectKind == NpcObjectKind.Destructible || HasCompleteOwnDropTable(monster))
        {
            this.PartitionDropGroups(monster.DropItemGroups ?? []);
        }
        else
        {
            this.PartitionDropGroups(monster.DropItemGroups ?? []);
            this.PartitionDropGroups(characterGroups, monster);
            this.PartitionDropGroups(map.DropItemGroups ?? [], monster);
            this.PartitionDropGroups(await GetQuestItemGroupsAsync(player).ConfigureAwait(false) ?? [], monster);
        }
    }

    private Item? GenerateSmallBonusDrop(MonsterDefinition monster)
    {
        if (!this._smallBonusDropsEnabled || monster.ObjectKind != NpcObjectKind.Monster || monster.NumberOfMaximumItemDrops <= 0
            || this._guaranteedDropGroups.Count > 0 || this._smallBonusDropGroups.Count == 0)
        {
            return null;
        }

        // Absolute probabilities: neither ordinary loot weights nor premium bonuses apply.
        var threshold = this._randomizer.NextDouble();
        if (this._smallBonusDropChance is { } totalChance)
        {
            if (threshold >= totalChance)
            {
                return null;
            }

            var index = this._randomizer.NextInt(0, this._smallBonusDropGroups.Count);
            return this.GenerateItemFromGroup(monster, this._smallBonusDropGroups[index]);
        }

        foreach (var group in this._smallBonusDropGroups)
        {
            var groupChance = this.GetSmallBonusGroupChance(group);
            if (threshold < groupChance)
            {
                return this.GenerateItemFromGroup(monster, group);
            }

            threshold -= groupChance;
        }

        return null;
    }

    /// <summary>
    /// Parses per-bonus chances, written as comma separated "bonus level=chance" pairs, for example "1=0.0033,5=0.03".
    /// </summary>
    /// <param name="value">The configured text. Null or white space means no per-bonus chances.</param>
    /// <returns>The chance per bonus level.</returns>
    /// <exception cref="FormatException">The text is malformed, repeats a level or has a chance outside 0 to 1.</exception>
    public static IReadOnlyDictionary<byte, double> ParseSmallBonusLevelChances(string? value)
    {
        var result = new Dictionary<byte, double>();
        if (string.IsNullOrWhiteSpace(value))
        {
            return result;
        }

        foreach (var pair in value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', StringSplitOptions.TrimEntries);
            if (parts.Length != 2
                || !byte.TryParse(parts[0], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var level)
                || !double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var chance)
                || !double.IsFinite(chance)
                || chance is < 0 or > 1
                || !result.TryAdd(level, chance))
            {
                throw new FormatException($"Invalid small bonus level chance '{pair}'. Expected unique 'level=chance' pairs with a chance from 0 to 1.");
            }
        }

        return result;
    }

    /// <summary>
    /// Calculates by which factor the experience part of dropped zen is scaled on a server.
    /// </summary>
    /// <param name="zenDropExperienceRate">The configured zen experience rate, or null for the normal calculation.</param>
    /// <param name="serverExperienceRate">The experience rate of the server.</param>
    /// <returns>1 when not configured (or the server rate is not positive), otherwise the zen rate divided by the server rate.</returns>
    public static double CalculateZenExperienceScale(float? zenDropExperienceRate, float serverExperienceRate)
    {
        if (zenDropExperienceRate is not { } zenRate || !float.IsFinite(zenRate) || zenRate < 0
            || !float.IsFinite(serverExperienceRate) || serverExperienceRate <= 0)
        {
            return 1;
        }

        return (double)zenRate / serverExperienceRate;
    }

    /// <summary>
    /// Gets the chance of a small-bonus group on this server. Groups with a fixed chance of 1 are never overridden.
    /// </summary>
    private double GetSmallBonusGroupChance(DropItemGroup group)
    {
        return group.Chance is > 0 and < 1
            && group.ItemLevel is { } level
            && this._smallBonusLevelChances.TryGetValue(level, out var chance)
                ? chance
                : group.Chance;
    }

    private void PartitionDropGroups(IEnumerable<DropItemGroup> groups, MonsterDefinition? monster = null)
    {
        foreach (var group in groups)
        {
            if (monster is not null && !IsGroupRelevant(monster, group))
            {
                continue;
            }

            if (group.ItemType == SpecialItemType.SmallBonus)
            {
                if (group.Chance > 0)
                {
                    this._smallBonusDropGroups.Add(group);
                }
            }
            else if (group.Chance >= 1.0)
            {
                this._guaranteedDropGroups.Add(group);
            }
            else
            {
                this._chanceDropGroups.Add(group);
            }
        }
    }

    private Item? GenerateItemDrop(DropItemGroup selectedGroup, ICollection<ItemDefinition> possibleItems)
    {
        var item = selectedGroup.ItemType switch
        {
            SpecialItemType.Ancient => this.GenerateRandomAncient(
                possibleItems.Count > 0 ? possibleItems : null,
                (selectedGroup as ItemDropItemGroup)?.AncientSet,
                (selectedGroup as ItemDropItemGroup)?.AncientBonusLevelTwoChance),
            SpecialItemType.Excellent => this.GenerateRandomExcellentItem(possibleItems: possibleItems),
            _ => this.GenerateRandomItem(possibleItems),
        };

        if (item is null)
        {
            return null;
        }

        if (item.Durability == 0)
        {
            item.Durability = item.GetMaximumDurabilityOfOnePiece();
        }

        if (selectedGroup is ItemDropItemGroup itemDropItemGroup)
        {
            this.ApplyBoxReward(item, itemDropItemGroup);
        }
        else if (selectedGroup.ItemLevel is { } itemLevel)
        {
            item.Level = itemLevel;
        }
        else
        {
            // no level defined, so it stays at 0.
        }

        item.Level = GetDroppedItemLevel(item.Definition!, Math.Min(item.Level, item.Definition!.MaximumItemLevel));

        return item;
    }

    private void ApplyBoxReward(Item item, ItemDropItemGroup group)
    {
        item.Level = (byte)this._randomizer.NextInt(group.MinimumLevel, group.MaximumLevel + 1);
        BoxRewardOptions.Apply(item, group, this._randomizer);
        if (item.Definition is { Group: 14, Number: GoldenCherryBlossomBranchNumber })
        {
            // A Golden Cherry Blossom Branch comes as 1 to 5 branches at once, each count equally likely.
            item.Durability = (byte)this._randomizer.NextInt(1, MaximumGoldenBranchesPerBox + 1);
        }
        else if (item.Definition is { Group: 14, Number: >= 88 and <= 89 })
        {
            // White and Red Cherry Blossom stacks are collected one branch per box, not born full.
            item.Durability = 1;
        }
    }

    private void ApplyOption(Item item, ItemOptionDefinition option)
    {
        for (int i = 0; i < option.MaximumOptionsPerItem; i++)
        {
            if (this._randomizer.NextRandomBool(option.AddChance))
            {
                var remainingOptions = option.PossibleOptions.Where(possibleOption => item.ItemOptions.All(link => link.ItemOption != possibleOption));
                var newOption = remainingOptions.SelectRandom(this._randomizer);
                if (newOption is null)
                {
                    break;
                }

                var itemOptionLink = new ItemOptionLink
                {
                    ItemOption = newOption,
                    Level = newOption.LevelDependentOptions
                        .Select(ldo => ldo.Level)
                        .Concat(newOption.LevelDependentOptions.Count > 0 ? [1] : []) // For base def/dmg opts level 1 is not an ItemOptionOfLevel entry
                        .Distinct()
                        .Where(l => l <= this._maxItemOptionLevelDrop)
                        .DefaultIfEmpty(0)
                        .SelectRandom(),
                };
                item.ItemOptions.Add(itemOptionLink);
            }
        }
    }

    private Item? GenerateRandomItem(ICollection<ItemDefinition>? possibleItems)
    {
        if (possibleItems is null || possibleItems.Count == 0)
        {
            return null;
        }

        var item = new TemporaryItem
        {
            Definition = possibleItems.ElementAt(this._randomizer.NextInt(0, possibleItems.Count)),
        };

        this.ApplyRandomOptions(item);

        return item;
    }

    private void ApplyRandomAncientOption(Item item, ItemSetGroup? requiredSet, double? bonusLevelTwoChance)
    {
        var ancientSet = requiredSet ?? item.Definition?.PossibleItemSetGroups
            .Where(g => g!.Options?.PossibleOptions.Any(o => object.Equals(o.OptionType, ItemOptionTypes.AncientOption)) ?? false)
            .SelectRandom(this._randomizer);
        if (ancientSet is null)
        {
            return;
        }

        var itemOfSet = ancientSet.Items.First(i => object.Equals(i.ItemDefinition, item.Definition));
        item.ItemSetGroups.Add(itemOfSet);

        // For example: +5str or +10str.
        if (itemOfSet.BonusOption is { } bonusOption)
        {
            var bonusOptionLink = new ItemOptionLink();
            bonusOptionLink.ItemOption = bonusOption;
            bonusOptionLink.Level = bonusLevelTwoChance is { } chance
                ? (byte)(this._randomizer.NextDouble() < chance ? 2 : 1)
                : bonusOption.LevelDependentOptions.Select(o => o.Level).SelectRandom();
            item.ItemOptions.Add(bonusOptionLink);
        }
    }

    private void AddRandomExcOptions(Item item)
    {
        var excellentOptions = item.Definition!.PossibleItemOptions.FirstOrDefault(
            o => o.PossibleOptions.Any(p => object.Equals(p.OptionType, ItemOptionTypes.Excellent)));

        if (excellentOptions is null)
        {
            return;
        }

        var existingOptionCount = item.ItemOptions.Count(o => object.Equals(o.ItemOption?.OptionType, ItemOptionTypes.Excellent));

        for (int i = existingOptionCount; i < excellentOptions.MaximumOptionsPerItem; i++)
        {
            if (i == 0)
            {
                // The first option is always added without a chance
                var newOption = excellentOptions.PossibleOptions.SelectRandom(this._randomizer);
                if (newOption is not null)
                {
                    item.ItemOptions.Add(new ItemOptionLink { ItemOption = newOption });
                    existingOptionCount++;
                }

                continue;
            }

            if (this._randomizer.NextRandomBool(excellentOptions.AddChance))
            {
                var newOption = excellentOptions.PossibleOptions.SelectRandom(this._randomizer);
                while (item.ItemOptions.Any(o => object.Equals(o.ItemOption, newOption)))
                {
                    newOption = excellentOptions.PossibleOptions.SelectRandom(this._randomizer);
                }

                if (newOption is not null)
                {
                    item.ItemOptions.Add(new ItemOptionLink { ItemOption = newOption });
                }
            }
        }
    }

    private Item? GenerateItemDropOrMoney(MonsterDefinition monster, DropItemGroup selectedGroup, int gainedExperience, out uint? droppedMoney)
    {
        droppedMoney = null;

        if (selectedGroup.PossibleItems?.Count > 0)
        {
            return this.GenerateItemFromGroup(monster, selectedGroup);
        }

        var item = this.GenerateSpecialItem(monster, selectedGroup);
        if (item is null && selectedGroup.ItemType == SpecialItemType.MoneyTenThousands
            && selectedGroup.ItemLevel is > 0 and var tenThousands)
        {
            droppedMoney = (uint)tenThousands * 10_000;
        }

        if (item is null && selectedGroup.ItemType == SpecialItemType.Money)
        {
            // A monster's own Zen group with an item level drops exactly this amount of Zen.
            droppedMoney = selectedGroup.ItemLevel is > 0 and var fixedAmount && monster.DropItemGroups.Contains(selectedGroup)
                ? fixedAmount
                : (uint)(Math.Max(0, gainedExperience) * this._zenExperienceScale + BaseMoneyDrop);
        }

        return item;
    }

    private Item? GenerateItemFromGroup(MonsterDefinition monster, DropItemGroup selectedGroup)
    {
        var isDropSpecificForMonster = monster.DropItemGroups.Contains(selectedGroup);
        if (isDropSpecificForMonster)
        {
            return this.GenerateItemDrop(selectedGroup, selectedGroup.PossibleItems!);
        }

        var monsterLevel = (int)monster[Stats.Level];
        var isJewel = selectedGroup.ItemType == SpecialItemType.Jewel;

        var filteredPossibleItems = selectedGroup.PossibleItems!
            .Where(it => CanDropAtMonsterLevel(it, monsterLevel)
                         && (isJewel || it.DropLevel == 0 || it.DropLevel > monsterLevel - DropLevelMaxGap))
            .ToList();

        return this.GenerateItemDrop(selectedGroup, filteredPossibleItems);
    }

    private Item? GenerateSpecialItem(MonsterDefinition monster, DropItemGroup selectedGroup)
    {
        var monsterLevel = (int)monster[Stats.Level];
        return selectedGroup.ItemType switch
        {
            SpecialItemType.Ancient => this.GenerateRandomAncient(),
            SpecialItemType.Excellent => this.GenerateRandomExcellentItem(monsterLevel),
            SpecialItemType.RandomItem => this.GenerateRandomItem(monsterLevel, false),
            SpecialItemType.SocketItem => this.GenerateRandomItem(monsterLevel, true),
            _ => null,
        };
    }

    private DropItemGroup? SelectRandomGroup(IEnumerable<DropItemGroup> groups, double totalChance, float premiumDropBonus = 0)
    {
        var remainingThreshold = this._randomizer.NextDouble();
        if (totalChance > 1.0)
        {
            remainingThreshold *= totalChance;
        }

        foreach (var group in groups)
        {
            var chance = PremiumDropChance.Weight(group, premiumDropBonus);
            if (remainingThreshold > chance)
            {
                remainingThreshold -= chance;
            }
            else
            {
                return group;
            }
        }

        return null;
    }

    private IList<ItemDefinition>? GetPossibleList(int monsterLevel, bool isSocketItem = false)
    {
        if (monsterLevel is < byte.MinValue or > byte.MaxValue)
        {
            return null;
        }

        var cache = isSocketItem ? this._droppableSocketItemsPerMonsterLevel : this._droppableItemsPerMonsterLevel;
        return cache[monsterLevel]
            ??= (from it in this._droppableItems
                 where CanDropAtMonsterLevel(it, monsterLevel)
                       && (it.DropLevel > monsterLevel - DropLevelMaxGap)
                       && (!isSocketItem || it.MaximumSockets > 0)
                 select it).ToList();
    }
}
