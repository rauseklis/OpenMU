// <copyright file="DeathKingInvasionConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// Configuration of the <see cref="DeathKingInvasionPlugIn"/>.
/// </summary>
public class DeathKingInvasionConfiguration : KillAllInvasionConfiguration
{
    /// <summary>
    /// Gets the default configuration: one Death King and 10 Death Bones in Dungeon, on both game servers, for
    /// 15 minutes or until all of them are killed. It starts at 17:30 and 22:30 server time; a game master can
    /// also start it with /startdeathking.
    /// </summary>
    public static DeathKingInvasionConfiguration Default => new()
    {
        TaskDuration = TimeSpan.FromMinutes(15),
        PreStartMessageDelay = TimeSpan.FromSeconds(3),
        StartMessage = "[{mapName}] Death King invasion!",
        EndMessage = "[{mapName}] Death King invasion has ended.",
        AllKilledMessage = "[{mapName}] The Death King and his bones have been defeated!",
        GoblinPointsPerKill = 0,
        Timetable = [new TimeOnly(17, 30), new TimeOnly(22, 30)],
        GameServerIds = [],
        Mobs =
        [
            new(InvasionMonsters.DeathKing, 1, [InvasionMaps.Dungeon], SpawnMapStrategy.AllMaps, announceDeath: true),
            new(InvasionMonsters.DeathBone, 10, [InvasionMaps.Dungeon], SpawnMapStrategy.AllMaps),
        ],
    };
}
