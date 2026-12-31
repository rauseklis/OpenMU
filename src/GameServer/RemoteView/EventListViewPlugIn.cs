// <copyright file="EventListViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The default implementation of the <see cref="IEventListViewPlugIn"/> which sends
/// one message per timed event to the game client.
/// </summary>
[PlugIn]
[Display(Name = "Event List View Plugin", Description = "Sends the running and upcoming timed events to the client, so it can show them in its event window.")]
[Guid("C3D9A7E2-1F4B-4A6C-9E35-2B8D0F6A1C44")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
public class EventListViewPlugIn : IEventListViewPlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventListViewPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public EventListViewPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc/>
    public async ValueTask ShowEventListAsync(IReadOnlyList<TimedEventInfo> events)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        var count = Math.Min(events.Count, byte.MaxValue);
        var serverTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, this._player.GameContext.ServerTimeZone);
        var serverSeconds = (uint)serverTime.TimeOfDay.TotalSeconds;
        for (var index = 0; index < count; index++)
        {
            await SendEntryAsync(connection, events[index], (byte)index, (byte)count, serverSeconds).ConfigureAwait(false);
        }
    }

    private static ValueTask SendEntryAsync(IConnection connection, TimedEventInfo info, byte index, byte count, uint serverSeconds)
    {
        int Write()
        {
            var length = EventListEntryRef.Length;
            var span = connection.Output.GetSpan(length)[..length];
            _ = new EventListEntryRef(span)
            {
                Index = index,
                Count = count,
                IsActive = info.IsActive,
                SecondsToNextStart = (uint)Math.Clamp(info.Wait.TotalSeconds, 0, uint.MaxValue),
                Name = info.Name,
                ServerSecondsOfDay = serverSeconds,
            };

            return length;
        }

        return connection.SendAsync(Write);
    }
}
