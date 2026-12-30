// <copyright file="EventListBroadcastPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Periodically sends the list of running and upcoming timed events to all players,
/// so the client's event window stays up to date. The client counts down locally
/// between the updates, so this only needs to resend occasionally.
/// </summary>
[PlugIn]
[Display(Name = "Event List Broadcast", Description = "Periodically sends the running and upcoming timed events to all players, for the event window.")]
[Guid("D8C1F3A6-4E72-4B59-9A0D-6F2B7C4E8A15")]
public sealed class EventListBroadcastPlugIn : IPeriodicTaskPlugIn
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);

    private readonly ConcurrentDictionary<IGameContext, DateTime> _lastSentUtc = new();

    /// <inheritdoc />
    public void ForceStart()
    {
        // Nothing to force: this task just broadcasts on its own interval.
    }

    /// <inheritdoc />
    public async ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        var nowUtc = DateTime.UtcNow;
        var lastSentUtc = this._lastSentUtc.GetValueOrDefault(gameContext);
        if (nowUtc - lastSentUtc < Interval)
        {
            return;
        }

        this._lastSentUtc[gameContext] = nowUtc;

        var events = TimedEventList.Collect(gameContext);
        if (events.Count == 0)
        {
            return;
        }

        await gameContext.ForEachPlayerAsync(player =>
            player.InvokeViewPlugInAsync<IEventListViewPlugIn>(v => v.ShowEventListAsync(events)).AsTask()).ConfigureAwait(false);
    }
}
