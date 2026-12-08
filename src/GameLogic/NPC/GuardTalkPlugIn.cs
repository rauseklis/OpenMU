// <copyright file="GuardTalkPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.NPC;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Views.NPC;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Lets the town guards answer with a short line when a player talks to them. No window stays open.
/// </summary>
[PlugIn]
[Display(Name = "Guard talk", Description = "Town guards answer with a short line when a player talks to them.")]
[Guid("6B1F2C3D-8E47-4A95-B0D1-2F7C9E4A5B13")]
public sealed class GuardTalkPlugIn : IPlayerTalkToNpcPlugIn
{
    /// <summary>
    /// The line the guards say.
    /// </summary>
    public const string Message = "Stay safe out there!";

    /// <inheritdoc />
    public async ValueTask PlayerTalksToNpcAsync(Player player, NonPlayerCharacter npc, NpcTalkEventArgs eventArgs)
    {
        if (eventArgs.HasBeenHandled
            || npc.Definition.ObjectKind != NpcObjectKind.Guard
            || npc.Definition.NpcWindow != NpcWindow.Undefined)
        {
            return;
        }

        eventArgs.HasBeenHandled = true;
        eventArgs.LeavesDialogOpen = false;
        await player.InvokeViewPlugInAsync<IShowMessageOfObjectPlugIn>(p => p.ShowMessageOfObjectAsync(Message, npc)).ConfigureAwait(false);
    }
}
