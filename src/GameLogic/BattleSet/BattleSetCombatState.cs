// <copyright file="BattleSetCombatState.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.BattleSet;

using System.Threading;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The defensive full set options of a battle set which act on a hit from a player. One instance per defending player.
/// </summary>
public sealed class BattleSetCombatState
{
    /// <summary>The number of hits of one kind which activate the adaptive armor.</summary>
    public const int AdaptiveArmorHits = 3;

    /// <summary>The duration of the adaptive armor.</summary>
    public static readonly TimeSpan AdaptiveArmorDuration = TimeSpan.FromSeconds(3);

    private readonly Lock _sync = new();
    private readonly Kind _physical = new();
    private readonly Kind _magic = new();

    /// <summary>Applies the options to a hit of another player.</summary>
    /// <param name="attributes">The attributes of the defender.</param>
    /// <param name="damage">The damage of the hit.</param>
    /// <param name="damageAttributes">The attributes of the hit.</param>
    /// <param name="isMagic">If set to <c>true</c>, the hit is wizardry or curse damage.</param>
    /// <param name="manaToll">The mana which the hit already takes from the defender.</param>
    /// <param name="now">The time of the hit.</param>
    /// <returns>The remaining damage, and the additional mana which is taken instead of damage.</returns>
    public (int Damage, float ManaToll) ApplyToHit(IAttributeSystem attributes, int damage, DamageAttributes damageAttributes, bool isMagic, float manaToll, DateTime now)
    {
        if (damage <= 0)
        {
            return (damage, 0);
        }

        if ((damageAttributes & (DamageAttributes.Critical | DamageAttributes.Excellent)) != 0)
        {
            damage -= (int)(damage * attributes[Stats.BattlePvpCriticalReduction]);
        }

        var adaptive = attributes[Stats.BattleAdaptiveArmorReduction];
        if (adaptive > 0 && this.IsAdapted(isMagic ? this._magic : this._physical, now))
        {
            damage -= (int)(damage * adaptive);
        }

        var availableMana = Math.Max(0, attributes[Stats.CurrentMana] - manaToll);
        var fromMana = (int)Math.Min(damage * attributes[Stats.BattleDamageFromManaRate], availableMana);
        return (damage - fromMana, fromMana);
    }

    private bool IsAdapted(Kind kind, DateTime now)
    {
        lock (this._sync)
        {
            if (now < kind.ActiveUntil)
            {
                return true;
            }

            if (++kind.Hits >= AdaptiveArmorHits)
            {
                // The armor adapts after this hit; the following ones are reduced.
                kind.Hits = 0;
                kind.ActiveUntil = now + AdaptiveArmorDuration;
            }

            return false;
        }
    }

    private sealed class Kind
    {
        public int Hits { get; set; }

        public DateTime ActiveUntil { get; set; }
    }
}
