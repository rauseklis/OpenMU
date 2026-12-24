// <copyright file="KillAllInvasionConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using System.ComponentModel.DataAnnotations;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Configuration of a <see cref="KillAllInvasionPlugInBase{TConfiguration}"/>: an invasion which ends when all its
/// monsters are killed.
/// </summary>
public class KillAllInvasionConfiguration : PeriodicInvasionConfiguration
{
    /// <summary>
    /// Gets or sets the ids of the game servers on which the event runs.
    /// When empty, it runs on every game server.
    /// </summary>
    [Display(Name = "Game Server Ids", Description = "The event runs only on these game servers (empty = all).", Order = 8)]
    public IList<byte> GameServerIds { get; set; } = [];

    /// <summary>
    /// Gets or sets the message which is shown instead of the end message when the event ends
    /// because all its monsters were killed.
    /// </summary>
    [Display(Name = "All Killed Message", Order = 9)]
    public LocalizedString AllKilledMessage { get; set; } = "[{mapName}] All invasion monsters have been defeated!";

    /// <summary>
    /// Gets or sets the Goblin Points which the killer of an event monster gets for each kill.
    /// </summary>
    [Display(Name = "Goblin Points Per Kill", Description = "The killer gets these Goblin Points (Cash Shop) for each killed event monster. 0 = none.", Order = 10)]
    public int GoblinPointsPerKill { get; set; }

    /// <summary>
    /// Gets or sets the ids of the game servers on which the event monsters are weaker.
    /// </summary>
    [Display(Name = "Weaker On Game Server Ids", Description = "On these game servers the event monsters have only the 'Weaker Strength' percentage of their values.", Order = 11)]
    public IList<byte> WeakerGameServerIds { get; set; } = [];

    /// <summary>
    /// Gets or sets the percentage of health, damage, defense, attack rate and defense rate which the
    /// event monsters have on the <see cref="WeakerGameServerIds"/> (50 = half).
    /// </summary>
    [Display(Name = "Weaker Strength (%)", Description = "Health, damage, defense, attack rate and defense rate in percent of the normal values (50 = half).", Order = 12)]
    public float WeakerStrengthPercentage { get; set; } = 50;

    /// <summary>
    /// Gets or sets the rectangles (per map) in which the event monsters must not spawn.
    /// </summary>
    [Display(Name = "Forbidden Spawn Zones", Description = "Rectangles (per map id) where the event monsters must not spawn.", Order = 13)]
    public IList<SpawnForbiddenZone> ForbiddenSpawnZones { get; set; } = [];

    /// <summary>
    /// Gets or sets the start times which replace the normal ones on the game servers of <see cref="ServerTimetableGameServerIds"/>.
    /// </summary>
    [Display(Name = "Server Start Times", Description = "The game servers below start only at these times, not at the normal ones.", Order = 30)]
    public IList<TimeOnly> ServerTimetable { get; set; } = [];

    /// <summary>
    /// Gets or sets the game servers which use their own start times.
    /// </summary>
    [Display(Name = "Server Start Times Game Server Ids", Description = "These game servers use the server start times.", Order = 31)]
    public IList<byte> ServerTimetableGameServerIds { get; set; } = [];

    /// <summary>
    /// Determines whether a scheduled start is due: the server start times replace the normal ones on their servers.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns><c>true</c>, if the event should start now.</returns>
    public bool IsScheduledStart(IGameContext gameContext)
    {
        var times = gameContext is IGameServerContext server && this.ServerTimetableGameServerIds.Contains(server.Id)
            ? this.ServerTimetable
            : this.Timetable;
        return new PeriodicTaskConfiguration { Timetable = times }.IsItTimeToStart(gameContext.ServerTimeZone);
    }
}
