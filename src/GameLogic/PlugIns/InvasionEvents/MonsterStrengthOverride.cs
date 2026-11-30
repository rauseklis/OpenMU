// <copyright file="MonsterStrengthOverride.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// A per-monster, per-game-server combat strength override for an invasion event.
/// Only the combat values (damage, defense, attack rate, defense rate) are scaled by
/// <see cref="CombatPercentage"/>; the health is never changed.
/// </summary>
public class MonsterStrengthOverride
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MonsterStrengthOverride"/> class.
    /// Required for serialization and UI binding.
    /// </summary>
    public MonsterStrengthOverride()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MonsterStrengthOverride"/> class.
    /// </summary>
    /// <param name="monsterId">The monster id this override applies to.</param>
    /// <param name="serverId">The game server id this override applies to.</param>
    /// <param name="combatPercentage">The combat strength in percent of the normal values (100 = unchanged).</param>
    public MonsterStrengthOverride(ushort monsterId, byte serverId, float combatPercentage)
    {
        this.MonsterId = monsterId;
        this.ServerId = serverId;
        this.CombatPercentage = combatPercentage;
    }

    /// <summary>
    /// Gets or sets the monster id this override applies to.
    /// </summary>
    [Required]
    public ushort MonsterId { get; set; }

    /// <summary>
    /// Gets or sets the game server id this override applies to.
    /// </summary>
    public byte ServerId { get; set; }

    /// <summary>
    /// Gets or sets the combat strength in percent of the normal values (100 = unchanged, 150 = +50%).
    /// The health is not affected.
    /// </summary>
    public float CombatPercentage { get; set; }
}
