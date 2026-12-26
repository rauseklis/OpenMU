// <copyright file="BattleArmors.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.BattleSet;
using MUnique.OpenMU.Persistence.Initialization.CharacterClasses;
using MUnique.OpenMU.Persistence.Initialization.Items;

/// <summary>
/// Adds the seven Battle armor sets, each a copy of an existing set under its own item number. The originals don't change.
/// Every piece has the same strength and requirements; a complete set has 1000 defense at +11 with the +16 option.
/// </summary>
public sealed class BattleArmors : InitializerBase
{
    private const byte HelmGroup = 7;
    private const byte ArmorGroup = 8;
    private const byte PantsGroup = 9;
    private const byte GlovesGroup = 10;
    private const byte BootsGroup = 11;

    // At +11 with the +16 option a piece shows: defense + 36 (level) + 16 (option).
    private const int FivePieceDefense = 148;
    private const int FourPieceDefense = 198;

    // With this drop level and +11, the values below give exactly 500 strength (including +16 by the option), agility and vitality.
    private const byte DropLevel = 56;
    private const int StrengthRequirement = 174;
    private const int AgilityAndVitalityRequirement = 180;
    private const int RequiredLevel = 200;

    // All Battle boots show the same moving speed.
    private const int BootsWalkSpeed = 2;

    private static readonly Set[] Sets =
    [
        new("Dragon", BattleSets.DragonNumber, 1, [HelmGroup, ArmorGroup, PantsGroup, GlovesGroup, BootsGroup], Knight: 2, AttackSpeed: 40),
        new("Legendary", BattleSets.LegendaryNumber, 3, [HelmGroup, ArmorGroup, PantsGroup, GlovesGroup, BootsGroup], Wizard: 2, AttackSpeed: 60),
        new("Guardian", BattleSets.GuardianNumber, 14, [HelmGroup, ArmorGroup, PantsGroup, GlovesGroup, BootsGroup], Elf: 2, AttackSpeed: 30),
        new("Red Wing", BattleSets.RedWingNumber, 40, [HelmGroup, ArmorGroup, PantsGroup, GlovesGroup, BootsGroup], Summoner: 2, AttackSpeed: 50),
        new("Light Plate", BattleSets.LightPlateNumber, 25, [HelmGroup, ArmorGroup, PantsGroup, GlovesGroup, BootsGroup], Lord: 1, AttackSpeed: 40),
        new("Sacred", BattleSets.SacredNumber, 59, [HelmGroup, ArmorGroup, PantsGroup, BootsGroup], RageFighter: 1),
        new("Storm Crow", BattleSets.StormCrowNumber, 15, [ArmorGroup, PantsGroup, GlovesGroup, BootsGroup], Gladiator: 1, AttackSpeed: 50),
    ];

    /// <summary>
    /// Initializes a new instance of the <see cref="BattleArmors"/> class.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    public BattleArmors(IContext context, GameConfiguration gameConfiguration)
        : base(context, gameConfiguration)
    {
    }

    /// <inheritdoc />
    public override void Initialize()
    {
        foreach (var set in Sets)
        {
            if (this.GameConfiguration.Items.Any(item => item.Group is >= HelmGroup and <= BootsGroup && item.Number == set.Number))
            {
                continue;
            }

            var pieces = set.Groups.Select(group => this.AddPiece(set, group)).ToList();
            this.AddSetBonuses(set, pieces);
        }
    }

    private ItemDefinition Template(byte group, short number)
        => this.GameConfiguration.Items.Single(item => item.Group == group && item.Number == number);

    private ItemDefinition AddPiece(Set set, byte group)
    {
        var template = this.Template(group, set.SourceNumber);
        var item = this.Context.CreateNew<ItemDefinition>();
        item.Group = group;
        item.Number = set.Number;
        item.Name = $"Battle {template.Name.Value}";
        item.SetGuid(group, set.Number);
        item.Width = template.Width;
        item.Height = template.Height;
        item.ItemSlot = template.ItemSlot;
        item.DropLevel = DropLevel;
        item.Durability = byte.MaxValue;
        item.MaximumItemLevel = BattleSets.ItemLevel;
        item.DropsFromMonsters = false;
        item.IsTradable = false;
        item.IsDroppable = false;
        item.IsSellableToNpc = false;
        item.IsPersonalStoreSellable = false;
        item.IsStorable = true;
        this.CreateItemRequirementIfNeeded(item, Stats.Level, RequiredLevel);
        this.CreateItemRequirementIfNeeded(item, Stats.TotalStrengthRequirementValue, StrengthRequirement);
        this.CreateItemRequirementIfNeeded(item, Stats.TotalAgilityRequirementValue, AgilityAndVitalityRequirement);
        this.CreateItemRequirementIfNeeded(item, Stats.TotalVitalityRequirementValue, AgilityAndVitalityRequirement);

        var classes = this.GameConfiguration.DetermineCharacterClasses(set.Wizard, set.Knight, set.Elf, set.Gladiator, set.Lord, set.Summoner, set.RageFighter);
        foreach (var characterClass in classes)
        {
            item.QualifiedCharacters.Add(characterClass);
        }

        // No excellent, harmony or socket options: all seven sets have exactly the same strength.
        item.PossibleItemOptions.Add(this.GameConfiguration.GetLuck());
        item.PossibleItemOptions.Add(this.GameConfiguration.GetDefenseOption());

        var defense = set.Groups.Length == 4 ? FourPieceDefense : FivePieceDefense;
        foreach (var source in template.BasePowerUpAttributes)
        {
            if (source.TargetAttribute == Stats.AttackSpeedAny || source.TargetAttribute == Stats.WalkSpeed)
            {
                continue;
            }

            var copy = this.Context.CreateNew<ItemBasePowerUpDefinition>();
            copy.TargetAttribute = source.TargetAttribute;
            copy.AggregateType = source.AggregateType;
            copy.BonusPerLevelTable = source.BonusPerLevelTable;
            copy.BaseValue = source.TargetAttribute == Stats.DefenseBase ? defense : source.BaseValue;
            item.BasePowerUpAttributes.Add(copy);
        }

        // The speed differs per class, so that each of them attacks about equally much faster.
        // Rage Fighters wear no gloves: their speed will come from the Battle claws, which are weapons.
        if (group == GlovesGroup)
        {
            item.BasePowerUpAttributes.Add(this.CreatePowerUp(Stats.AttackSpeedAny, set.AttackSpeed));
        }

        if (group == BootsGroup)
        {
            item.BasePowerUpAttributes.Add(this.CreatePowerUp(Stats.WalkSpeed, BootsWalkSpeed));
        }

        this.GameConfiguration.Items.Add(item);
        return item;
    }

    private ItemBasePowerUpDefinition CreatePowerUp(AttributeDefinition attribute, float value)
    {
        var powerUp = this.Context.CreateNew<ItemBasePowerUpDefinition>();
        powerUp.TargetAttribute = attribute.GetPersistent(this.GameConfiguration);
        powerUp.BaseValue = value;
        powerUp.AggregateType = AggregateType.AddRaw;
        return powerUp;
    }

    private void AddSetBonuses(Set set, List<ItemDefinition> pieces)
    {
        // The same level bonus of a complete set (+10% defense) as the original set has.
        var templates = this.Template(ArmorGroup, set.SourceNumber).PossibleItemSetGroups.Where(group => group.AlwaysApplies).ToList();
        foreach (var template in templates)
        {
            var group = this.Context.CreateNew<ItemSetGroup>();
            group.Name = $"Battle {set.Name} armor bonus (Level {template.SetLevel})";
            group.AlwaysApplies = true;
            group.CountDistinct = template.CountDistinct;
            group.MinimumItemCount = pieces.Count;
            group.SetLevel = template.SetLevel;
            group.Options = template.Options;
            foreach (var item in pieces)
            {
                var member = this.Context.CreateNew<ItemOfItemSet>();
                member.SetGuid(item.Group, item.Number, template.SetLevel == 0 ? byte.MaxValue : (byte)template.SetLevel);
                member.ItemDefinition = item;
                member.ItemSetGroup = group;
                group.Items.Add(member);
                item.PossibleItemSetGroups.Add(group);
            }

            this.GameConfiguration.ItemSetGroups.Add(group);
        }
    }

    private sealed record Set(
        string Name,
        short Number,
        short SourceNumber,
        byte[] Groups,
        int AttackSpeed = 0,
        int Wizard = 0,
        int Knight = 0,
        int Elf = 0,
        int Gladiator = 0,
        int Lord = 0,
        int Summoner = 0,
        int RageFighter = 0);
}
