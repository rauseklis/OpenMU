// <copyright file="PreviewShields.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;

/// <summary>
/// Adds thirteen new shield items (group 6, numbers 22-34) so their client models can be looked at in game.
/// Each one is a clone of the Skull Shield (group 6, number 6), which qualifies for almost every class
/// (Dark Wizard, Dark Knight, Fairy Elf, Magic Gladiator, Dark Lord). They do not drop anywhere; stats are
/// provisional. The ones that are not kept are removed again later.
/// </summary>
internal sealed class PreviewShields : InitializerBase
{
    private const byte ShieldGroup = 6;
    private const byte SkullShieldNumber = 6;

    // NewNumber, Name (the client model is mapped by group+number on the client side).
    private static readonly (byte NewNumber, string Name)[] Definitions =
    {
        (22, "Shield 23"),
        (23, "Shield 26"),
        (24, "Shield 27"),
        (25, "Ambition Shield"),
        (26, "War 2.0 Shield"),
        (27, "Apocalypse Shield"),
        (28, "Growlance Shield"),
        (29, "Lightning Shield"),
        (30, "Alacran Shield"),
        (31, "Pluma Shield"),
        (32, "Rapide Shield"),
        (33, "Vis Shield"),
        (34, "Ghost Horse Shield"),
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="PreviewShields"/> class.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    public PreviewShields(IContext context, GameConfiguration gameConfiguration)
        : base(context, gameConfiguration)
    {
    }

    /// <inheritdoc />
    public override void Initialize()
    {
        var source = this.GameConfiguration.Items.FirstOrDefault(i => i.Group == ShieldGroup && i.Number == SkullShieldNumber);
        if (source is null)
        {
            return;
        }

        foreach (var definition in Definitions)
        {
            if (this.GameConfiguration.Items.Any(i => i.Group == ShieldGroup && i.Number == definition.NewNumber))
            {
                continue;
            }

            this.CloneShield(source, definition.NewNumber, definition.Name);
        }
    }

    private void CloneShield(ItemDefinition source, byte newNumber, string name)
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
