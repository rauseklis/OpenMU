// <copyright file="WhiteRabbitInvasionConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// Configuration of the <see cref="WhiteRabbitInvasionPlugIn"/>.
/// </summary>
public class WhiteRabbitInvasionConfiguration : KillAllInvasionConfiguration
{
    /// <summary>
    /// Gets the default configuration: 10 White Rabbits each in Lorencia, Noria, Devias and Elbeland, on both game servers,
    /// for 15 minutes or until all of them are killed. It starts 6 times a day (02:30, 06:30, 11:30, 16:30, 21:30, 23:30 server time); a game master can also start it
    /// with /startrabbit.
    /// </summary>
    public static WhiteRabbitInvasionConfiguration Default => new()
    {
        TaskDuration = TimeSpan.FromMinutes(15),
        PreStartMessageDelay = TimeSpan.FromSeconds(3),
        StartMessage = "[{mapName}] White Rabbit invasion!",
        EndMessage = "[{mapName}] White Rabbit invasion has ended.",
        AllKilledMessage = "[{mapName}] All White Rabbits have been caught!",
        GoblinPointsPerKill = 0,
        Timetable = [new TimeOnly(2, 30), new TimeOnly(6, 30), new TimeOnly(11, 30), new TimeOnly(16, 30), new TimeOnly(21, 30), new TimeOnly(23, 30)],
        GameServerIds = [],
        Mobs =
        [
            new(InvasionMonsters.WhiteRabbit, 10, [InvasionMaps.Lorencia, InvasionMaps.Noria, InvasionMaps.Devias, InvasionMaps.Elbeland], SpawnMapStrategy.AllMaps),
        ],
    };
}
