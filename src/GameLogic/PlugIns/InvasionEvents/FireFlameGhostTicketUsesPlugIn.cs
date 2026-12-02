// <copyright file="FireFlameGhostTicketUsesPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A Blood Castle, Devil Square or Kalima ticket which a Fire Flame Ghost drops has one use
/// (a ticket item has 10 uses by default).
/// </summary>
[PlugIn]
[Display(Name = "Fire Flame Ghost Ticket Uses", Description = "Blood Castle, Devil Square and Kalima tickets dropped by the Fire Flame Ghost have one use.")]
[Guid("A837626D-29B5-4A14-9029-6D005B5A8892")]
public sealed class FireFlameGhostTicketUsesPlugIn : IMonsterItemDropPlugIn
{
    private const byte TicketGroup = 13;

    private const short FirstTicketNumber = 46;

    private const short LastTicketNumber = 48;

    /// <inheritdoc />
    public void ItemDropping(AttackableNpcBase monster, Player killer, Item item, CancelEventArgs eventArgs)
    {
        if (monster.Definition.Number == InvasionMonsters.FireFlameGhost
            && item.Definition is { Group: TicketGroup, Number: >= FirstTicketNumber and <= LastTicketNumber })
        {
            item.Durability = 1;
        }
    }
}
