// <copyright file="WeaponSkillRuleTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlayerActions.Skills;

/// <summary>
/// Tests that attack skills need a weapon, while buffs don't.
/// </summary>
[TestFixture]
public class WeaponSkillRuleTests
{
    /// <summary>
    /// Without a weapon the attack skill is refused and the buff is not; with a weapon nothing is refused.
    /// </summary>
    /// <param name="skillNumber">The skill number.</param>
    /// <param name="weapons">The number of equipped weapons.</param>
    /// <param name="expected">Whether the skill is refused.</param>
    [TestCase(41, 0, true, TestName = "Twisting Slash without a weapon")]
    [TestCase(41, 1, false, TestName = "Twisting Slash with a weapon")]
    [TestCase(262, 0, true, TestName = "Chain Drive without a weapon")]
    [TestCase(55, 0, true, TestName = "Fire Slash without a weapon")]
    [TestCase(60, 0, false, TestName = "Force without a weapon")]
    [TestCase(9, 0, false, TestName = "Evil Spirit without a weapon")]
    [TestCase(48, 0, false, TestName = "Greater Fortitude without a weapon")]
    public async ValueTask BlocksAttackSkillsWithoutWeaponAsync(short skillNumber, int weapons, bool expected)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.Attributes!.AddElement(new SimpleElement(weapons, AggregateType.AddRaw), Stats.EquippedWeaponCount);

        var isBlocked = WeaponSkillRule.IsBlocked(player, new Skill { Number = skillNumber });

        Assert.That(isBlocked, Is.EqualTo(expected));
    }
}
