// <copyright file="BuffStripping.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.BattleSet;

using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The "strip buff" option of the battle sets: a hit on a player may remove one of their active skill buffs.
/// Potions, scrolls, seals and other paid or event effects are not skill buffs and are never removed.
/// </summary>
public static class BuffStripping
{
    /// <summary>
    /// The magic effect numbers of the buffs which character skills (and the elf soldier) give.
    /// </summary>
    private static readonly HashSet<short> SkillBuffNumbers =
    [
        1, // Greater Damage
        2, // Greater Defense
        3, // Elf Soldier buff
        4, // Soul Barrier
        5, // Increase Critical Damage
        6, // Infinity Arrow
        8, // Swell Life (Greater Fortitude)
        71, // Damage Reflection
        81, // Berserker
        82, // Expansion of Wizardry
        129, // Ignore Defense
        130, // Increase Health
        131, // Increase Block
        135, // Swell Life proficiency
        138, // Expansion of Wizardry strengthener
        139, // Expansion of Wizardry mastery
        148, // Increase Critical Damage mastery
        153, // Increase Block power up
        154, // Increase Block mastery
        155, // Increase Health strengthener
        200, // Defense (shield block)
    ];

    /// <summary>Determines whether the effect is a buff which can be stripped.</summary>
    /// <param name="effectNumber">The magic effect number.</param>
    /// <returns><c>true</c>, if it can be stripped.</returns>
    public static bool IsStrippable(short effectNumber) => SkillBuffNumbers.Contains(effectNumber);

    /// <summary>Removes one random buff of the target with the strip chance of the attacker.</summary>
    /// <param name="attacker">The attacking player.</param>
    /// <param name="target">The hit player.</param>
    public static async ValueTask TryStripAsync(Player attacker, Player target)
    {
        var chance = attacker.Attributes?[Stats.BattleStripBuffChance] ?? 0;
        if (chance <= 0 || !Rand.NextRandomBool(chance))
        {
            return;
        }

        var buff = target.MagicEffectList.GetActiveEffectsSnapshot()
            .Where(effect => IsStrippable(effect.Id))
            .SelectRandom();
        if (buff is not null)
        {
            await buff.DisposeAsync().ConfigureAwait(false);
        }
    }
}
