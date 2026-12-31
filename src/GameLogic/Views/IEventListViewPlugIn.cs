// <copyright file="IEventListViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views;

using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

/// <summary>
/// Interface of a view whose client can show the running and upcoming timed events to the player.
/// </summary>
public interface IEventListViewPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the list of timed events, so the client can show them in its event window.
    /// </summary>
    /// <param name="events">The running and upcoming events.</param>
    ValueTask ShowEventListAsync(IReadOnlyList<TimedEventInfo> events);
}
