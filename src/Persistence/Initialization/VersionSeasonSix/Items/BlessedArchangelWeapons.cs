// <copyright file="BlessedArchangelWeapons.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.Persistence.Initialization.CharacterClasses;

/// <summary>
/// Adds six "Blessed" Archangel weapons as separate new items, one tier above the Divine weapons.
/// For now each one is a clone of its Divine counterpart (provisional stats); the balance is tuned later.
/// They do not drop anywhere yet.
/// <list type="bullet">
/// <item>(0, 51) Blessed Divine Sword of Archangel - Dark Knight, Magic Gladiator.</item>
/// <item>(0, 61) Blessed Archangel's Absolute Claws - Rage Fighter.</item>
/// <item>(2, 25) Blessed Divine Scepter of Archangel - Dark Lord.</item>
/// <item>(4, 30) Blessed Divine Crossbow of Archangel - Fairy Elf.</item>
/// <item>(5, 49) Blessed Divine Staff of Archangel - Dark Wizard, Magic Gladiator.</item>
/// <item>(5, 50) Blessed Divine Stick of the Archangel - Summoner.</item>
/// </list>
/// </summary>
internal sealed class BlessedArchangelWeapons : InitializerBase
{
    private const int DarkLordClassNumber = (int)CharacterClassNumber.DarkLord;
    private const int LordEmperorClassNumber = (int)CharacterClassNumber.LordEmperor;

    // NewNumber, Group, SourceNumber (the Divine weapon to clone), Name, ExcludeDarkLord.
    private static readonly (byte NewNumber, byte Group, byte SourceNumber, string Name, bool ExcludeDarkLord)[] Definitions =
    {
        (51, 0, 19, "Blessed Divine Sword of Archangel", true),
        (61, 0, 56, "Blessed Archangel's Absolute Claws", false),
        (25, 2, 13, "Blessed Divine Scepter of Archangel", false),
        (30, 4, 18, "Blessed Divine Crossbow of Archangel", false),
        (49, 5, 10, "Blessed Divine Staff of Archangel", false),
        (50, 5, 36, "Blessed Divine Stick of the Archangel", false),
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="BlessedArchangelWeapons"/> class.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    public BlessedArchangelWeapons(IContext context, GameConfiguration gameConfiguration)
        : base(context, gameConfiguration)
    {
    }

    /// <inheritdoc />
    public override void Initialize()
    {
        foreach (var definition in Definitions)
        {
            if (this.GameConfiguration.Items.Any(i => i.Group == definition.Group && i.Number == definition.NewNumber))
            {
                continue;
            }

            var source = this.GameConfiguration.Items.FirstOrDefault(i => i.Group == definition.Group && i.Number == definition.SourceNumber);
            if (source is null)
            {
                continue;
            }

            this.CloneWeapon(source, definition.NewNumber, definition.Name, definition.ExcludeDarkLord);
        }
    }

    private void CloneWeapon(ItemDefinition source, byte newNumber, string name, bool excludeDarkLord)
    {
        var item = this.Context.CreateNew<ItemDefinition>();
        this.GameConfiguration.Items.Add(item);
        item.Name = name;
        item.Group = source.Group;
        item.Number = newNumber;
        item.Width = source.Width;
        item.Height = source.Height;
        item.DropLevel = source.DropLevel;
        item.MaximumItemLevel = source.MaximumItemLevel;
        item.MaximumDropLevel = source.MaximumDropLevel;
        item.Durability = source.Durability;
        item.Value = source.Value;
        item.DropsFromMonsters = false;
        item.SetGuid(item.Group, item.Number);
        item.ItemSlot = source.ItemSlot;
        item.Skill = source.Skill;

        foreach (var characterClass in source.QualifiedCharacters)
        {
            if (excludeDarkLord && (characterClass.Number == DarkLordClassNumber || characterClass.Number == LordEmperorClassNumber))
            {
                continue;
            }

            item.QualifiedCharacters.Add(characterClass);
        }

        foreach (var powerUp in source.BasePowerUpAttributes)
        {
            var clone = this.Context.CreateNew<ItemBasePowerUpDefinition>();
            clone.TargetAttribute = powerUp.TargetAttribute;
            clone.BaseValue = powerUp.BaseValue;
            clone.AggregateType = powerUp.AggregateType;
            clone.BonusPerLevelTable = powerUp.BonusPerLevelTable;
            item.BasePowerUpAttributes.Add(clone);
        }

        foreach (var requirement in source.Requirements)
        {
            var clone = this.Context.CreateNew<AttributeRequirement>();
            clone.Attribute = requirement.Attribute;
            clone.MinimumValue = requirement.MinimumValue;
            item.Requirements.Add(clone);
        }

        foreach (var option in source.PossibleItemOptions)
        {
            item.PossibleItemOptions.Add(option);
        }
    }
}
