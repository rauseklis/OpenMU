// <copyright file="IScheduledEventPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

/// <summary>
/// An event with its own schedule, e.g. a weekly one, which the client can show in its event window.
/// </summary>
public interface IScheduledEventPlugIn
{
    /// <summary>
    /// Gets the time until the next start of the event.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The time to wait, or <c>null</c> if the event isn't scheduled on this server.</returns>
    TimeSpan? GetTimeUntilStart(IGameContext gameContext);

    /// <summary>
    /// Determines whether the event runs right now.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns><c>true</c>, if it runs.</returns>
    bool IsActive(IGameContext gameContext);
}
