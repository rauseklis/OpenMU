// <copyright file="EventListOnEnterWorldPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sends the list of running and upcoming timed events to a player when they enter the world,
/// so the event window already has data when it's first opened.
/// </summary>
[PlugIn]
[Display(Name = "Event List On Enter World", Description = "Sends the running and upcoming timed events to a player when they enter the world, for the event window.")]
[Guid("6B2E9D40-7C15-4A38-8E51-3F9A0C6D2B74")]
public sealed class EventListOnEnterWorldPlugIn : IPlayerStateChangedPlugIn
{
    /// <inheritdoc />
    public async ValueTask PlayerStateChangedAsync(Player player, State previousState, State currentState)
    {
        if (currentState != PlayerState.EnteredWorld)
        {
            return;
        }

        var events = TimedEventList.Collect(player.GameContext);
        if (events.Count == 0)
        {
            return;
        }

        await player.InvokeViewPlugInAsync<IEventListViewPlugIn>(v => v.ShowEventListAsync(events)).ConfigureAwait(false);
    }
}
