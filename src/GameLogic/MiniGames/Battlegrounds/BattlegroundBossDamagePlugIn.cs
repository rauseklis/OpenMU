// <copyright file="BattlegroundBossDamagePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Counts the damage which the teams do to the boss of the Altar of Spirits.
/// </summary>
[PlugIn]
[Display(Name = nameof(BattlegroundBossDamagePlugIn), Description = "Counts the damage of the teams to the Altar of Spirits boss.")]
[Guid("D3A7B5E1-4C28-4F90-9E16-7A2B8C0D5F47")]
public sealed class BattlegroundBossDamagePlugIn : IAttackableGotHitPlugIn
{
    /// <inheritdoc />
    public void AttackableGotHit(IAttackable attackable, IAttacker attacker, HitInfo hitInfo)
    {
        var player = attacker as Player ?? (attacker as IPlayerSurrogate)?.Owner;
        if (attackable is Monster && player?.CurrentMiniGame is BattlegroundContext context)
        {
            context.RecordBossDamage(attackable, player, hitInfo.HealthDamage + hitInfo.ShieldDamage);
        }
    }
}
