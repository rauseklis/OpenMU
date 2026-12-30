// <copyright file="WeaponSkillRule.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Skills;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The attack skills which swing the weapon and therefore need one in hand.
/// Buffs and spells (e.g. Evil Spirit, Flame, the Force skills of the Dark Lord) are not in the list.
/// </summary>
public static class WeaponSkillRule
{
    private static readonly HashSet<short> WeaponSkillNumbers =
    [
        41, // Twisting Slash
        42, // Rageful Blow
        43, // Death Stab
        47, // Impale
        55, // Fire Slash
        56, // Power Slash
        57, // Spiral Slash
        232, // Strike of Destruction
        236, // Flame Strike
        260, // Killing Blow
        261, // Beast Uppercut
        262, // Chain Drive
    ];

    /// <summary>
    /// Determines whether the player may not use the skill, because it needs a weapon and no weapon is equipped.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="skill">The skill, which may be a master skill.</param>
    /// <returns><c>true</c>, if the skill is refused.</returns>
    public static bool IsBlocked(Player player, Skill skill)
    {
        return WeaponSkillNumbers.Contains(skill.GetBaseSkill().Number)
               && player.Attributes is { } attributes
               && attributes[Stats.EquippedWeaponCount] == 0;
    }
}
