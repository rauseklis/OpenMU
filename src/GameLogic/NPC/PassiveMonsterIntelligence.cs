// <copyright file="PassiveMonsterIntelligence.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.NPC;

/// <summary>
/// The intelligence of a monster which never attacks: it doesn't choose a target, not even when it is hit,
/// and only walks around randomly while players are near (e.g. the Fortune Pouch).
/// </summary>
public class PassiveMonsterIntelligence : BasicMonsterIntelligence
{
    /// <inheritdoc />
    public override void RegisterHit(IAttacker attacker)
    {
        // A passive monster doesn't fight back.
    }

    /// <inheritdoc />
    protected override ValueTask<IAttackable?> SearchNextTargetAsync() => ValueTask.FromResult<IAttackable?>(null);
}
