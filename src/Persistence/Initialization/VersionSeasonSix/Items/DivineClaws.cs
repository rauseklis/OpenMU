// <copyright file="DivineClaws.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Items;

/// <summary>
/// Adds the Divine Claws of the Archangel (group 0, number 56) without altering the other weapons.
/// It is a Rage Fighter glove weapon with the same skill, luck and options as the other claws, and
/// drops only from the Red Ribbon Box (configured in <see cref="RibbonBoxRewards"/>).
/// </summary>
internal sealed class DivineClaws : Weapons
{
    private const byte ClawNumber = 56;
    private const string WeaponDamageTableName = "Damage Increase (Weapons)";

    /// <summary>
    /// Initializes a new instance of the <see cref="DivineClaws"/> class.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    public DivineClaws(IContext context, GameConfiguration gameConfiguration)
        : base(context, gameConfiguration)
    {
    }

    /// <inheritdoc />
    public override void Initialize()
    {
        if (this.GameConfiguration.Items.Any(i => i.Group == (byte)ItemGroups.Swords && i.Number == ClawNumber))
        {
            return;
        }

        var damageTable = this.GameConfiguration.ItemLevelBonusTables.Single(t => t.Name == WeaponDamageTableName);

        // The Phoenix Soul Star is the other end-game claw; reuse its hand slot and class list for parity.
        var template = this.GameConfiguration.Items.Single(i => i.Group == (byte)ItemGroups.Swords && i.Number == 35);

        var item = this.Context.CreateNew<ItemDefinition>();
        this.GameConfiguration.Items.Add(item);
        item.Name = "Divine Claws of the Archangel";
        item.Group = (byte)ItemGroups.Swords;
        item.Number = ClawNumber;
        item.Height = 2;
        item.Width = 1;
        item.DropLevel = 138;
        item.MaximumItemLevel = MaximumItemLevel;
        item.DropsFromMonsters = false;
        item.SetGuid(item.Group, item.Number);

        // A glove weapon that can be equipped in the left or the right hand.
        item.ItemSlot = template.ItemSlot;

        // Phoenix Shot (270), the same skill as the Phoenix Soul Star claw.
        item.Skill = this.GameConfiguration.Skills.First(s => s.Number == 270);

        item.Durability = 100;

        // Rage Fighter only, like the other claws.
        foreach (var characterClass in template.QualifiedCharacters)
        {
            item.QualifiedCharacters.Add(characterClass);
        }

        var minDamagePowerUp = this.CreateItemBasePowerUpDefinition(Stats.MinimumPhysBaseDmgByWeapon, 130, AggregateType.AddRaw);
        minDamagePowerUp.BonusPerLevelTable = damageTable;
        item.BasePowerUpAttributes.Add(minDamagePowerUp);

        var maxDamagePowerUp = this.CreateItemBasePowerUpDefinition(Stats.MaximumPhysBaseDmgByWeapon, 138, AggregateType.AddRaw);
        maxDamagePowerUp.BonusPerLevelTable = damageTable;
        item.BasePowerUpAttributes.Add(maxDamagePowerUp);

        item.BasePowerUpAttributes.Add(this.CreateItemBasePowerUpDefinition(Stats.AttackSpeedByWeapon, 40, AggregateType.AddRaw));

        // No level requirement, like the other Divine Archangel weapons.
        this.CreateItemRequirementIfNeeded(item, Stats.TotalStrengthRequirementValue, 224);
        this.CreateItemRequirementIfNeeded(item, Stats.TotalAgilityRequirementValue, 89);

        // Skill, luck and the physical add options, exactly like the other claws / Divine weapons.
        item.PossibleItemOptions.Add(this.Luck);
        item.PossibleItemOptions.Add(this.GameConfiguration.ItemOptions.Single(o => o.Name == ExcellentOptions.PhysicalAttackOptionsName));
        item.PossibleItemOptions.Add(this.GameConfiguration.ItemOptions.Single(o => o.Name == HarmonyOptions.PhysicalAttackOptionsName));
        item.PossibleItemOptions.Add(this.PhysicalDamageOption);

        item.BasePowerUpAttributes.Add(this.CreateItemBasePowerUpDefinition(Stats.EquippedWeaponCount, 1, AggregateType.AddRaw));
        item.BasePowerUpAttributes.Add(this.CreateItemBasePowerUpDefinition(Stats.DoubleWieldWeaponCount, 1, AggregateType.AddRaw));
        item.BasePowerUpAttributes.Add(this.CreateItemBasePowerUpDefinition(Stats.IsGloveWeaponEquipped, 1, AggregateType.AddRaw));
    }
}
