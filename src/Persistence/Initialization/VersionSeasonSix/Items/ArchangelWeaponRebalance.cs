// <copyright file="ArchangelWeaponRebalance.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// Rebalances the six Divine and six Blessed Archangel weapons.
/// <para>
/// The Divine weapons are brought down close to a +5 excellent box weapon of the same class; their only remaining
/// edge is the high attack speed (50). The Blessed weapons sit one tier above the Divine ones and use attack speed 30.
/// </para>
/// <para>
/// Only the weapon base damage, the attack speed and (for the magic weapons) the staff/scepter rise are changed.
/// The per-level bonus tables, the possible item options and the requirements are left untouched.
/// </para>
/// <list type="bullet">
/// <item>(0, 19) Divine Sword of Archangel - Dark Knight, Magic Gladiator.</item>
/// <item>(0, 56) Divine Claws of the Archangel - Rage Fighter.</item>
/// <item>(2, 13) Divine Scepter of Archangel - Dark Lord.</item>
/// <item>(4, 18) Divine Crossbow of Archangel - Fairy Elf.</item>
/// <item>(5, 10) Divine Staff of Archangel - Dark Wizard, Magic Gladiator.</item>
/// <item>(5, 36) Divine Stick of Archangel - Summoner.</item>
/// <item>(0, 51) Blessed Divine Sword of Archangel.</item>
/// <item>(0, 61) Blessed Archangel's Absolute Claws.</item>
/// <item>(2, 25) Blessed Divine Scepter of Archangel.</item>
/// <item>(4, 30) Blessed Divine Crossbow of Archangel.</item>
/// <item>(5, 49) Blessed Divine Staff of Archangel.</item>
/// <item>(5, 50) Blessed Divine Stick of the Archangel.</item>
/// </list>
/// </summary>
internal sealed class ArchangelWeaponRebalance : InitializerBase
{
    // Group, Number, MinDamage, MaxDamage, AttackSpeed, Rise (0 = physical weapon, no rise), IsScepter (scepter rise instead of staff rise).
    private static readonly (byte Group, short Number, int Min, int Max, int Speed, int Rise, bool IsScepter)[] Definitions =
    {
        // Divine weapons (attack speed 50 is their only edge over a +5 excellent box weapon).
        (0, 19, 137, 150, 50, 0, false),   // Divine Sword of Archangel
        (0, 56, 111, 117, 40, 0, false),   // Divine Claws of the Archangel
        (2, 13, 115, 126, 50, 40, true),   // Divine Scepter of Archangel
        (4, 18, 180, 203, 50, 0, false),   // Divine Crossbow of Archangel
        (5, 10, 72, 78, 50, 60, false),    // Divine Staff of Archangel
        (5, 36, 64, 66, 50, 51, false),    // Divine Stick of Archangel

        // Blessed weapons (one tier above Divine, attack speed 30).
        (0, 51, 148, 162, 30, 0, false),   // Blessed Divine Sword of Archangel
        (0, 61, 120, 126, 30, 0, false),   // Blessed Archangel's Absolute Claws
        (2, 25, 124, 136, 30, 50, true),   // Blessed Divine Scepter of Archangel
        (4, 30, 204, 224, 30, 0, false),   // Blessed Divine Crossbow of Archangel
        (5, 49, 78, 84, 30, 63, false),    // Blessed Divine Staff of Archangel
        (5, 50, 69, 71, 30, 54, false),    // Blessed Divine Stick of the Archangel
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="ArchangelWeaponRebalance"/> class.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    public ArchangelWeaponRebalance(IContext context, GameConfiguration gameConfiguration)
        : base(context, gameConfiguration)
    {
    }

    /// <inheritdoc />
    public override void Initialize()
    {
        foreach (var def in Definitions)
        {
            var item = this.GameConfiguration.Items.FirstOrDefault(i => i.Group == def.Group && i.Number == def.Number);
            if (item is null)
            {
                continue;
            }

            SetBaseValue(item, Stats.MinimumPhysBaseDmgByWeapon, def.Min);
            SetBaseValue(item, Stats.MaximumPhysBaseDmgByWeapon, def.Max);
            SetBaseValue(item, Stats.AttackSpeedByWeapon, def.Speed);
            if (def.Rise > 0)
            {
                SetBaseValue(item, def.IsScepter ? Stats.ScepterRise : Stats.StaffRise, def.Rise);
            }
        }
    }

    private static void SetBaseValue(ItemDefinition item, AttributeDefinition attribute, float value)
    {
        var powerUp = item.BasePowerUpAttributes.FirstOrDefault(p => p.TargetAttribute?.Id == attribute.Id);
        if (powerUp is not null)
        {
            powerUp.BaseValue = value;
        }
    }
}
