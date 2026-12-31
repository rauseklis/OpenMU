// <copyright file="ITimedEventPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

/// <summary>
/// An event with fixed start times, which the client can show in its event window.
/// </summary>
public interface ITimedEventPlugIn
{
    /// <summary>
    /// Gets the start times of the event on the game server.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The start times of day, in the time zone of the server.</returns>
    IList<TimeOnly> GetStartTimes(IGameContext gameContext);

    /// <summary>
    /// Determines whether the event runs right now.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns><c>true</c>, if it runs.</returns>
    bool IsActive(IGameContext gameContext);
}
