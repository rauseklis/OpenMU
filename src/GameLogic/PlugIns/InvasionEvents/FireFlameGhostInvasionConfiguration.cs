// <copyright file="FireFlameGhostInvasionConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// Configuration of the <see cref="FireFlameGhostInvasionPlugIn"/>.
/// </summary>
public class FireFlameGhostInvasionConfiguration : KillAllInvasionConfiguration
{
    /// <summary>
    /// Gets the default configuration: 10 Fire Flame Ghosts on Kanturu Ruins and 10 on Aida at the same time,
    /// on game servers 0 and 1, for 10 minutes or until all of them are killed; each kill gives the killer
    /// 10 Goblin Points. There is no daily time yet; a game master starts it with /startghost.
    /// </summary>
    public static FireFlameGhostInvasionConfiguration Default => new()
    {
        TaskDuration = TimeSpan.FromMinutes(10),
        PreStartMessageDelay = TimeSpan.FromSeconds(3),
        StartMessage = "[{mapName}] Fire Flame Ghost invasion! Ghostly flames rise...",
        EndMessage = "[{mapName}] Fire Flame Ghost invasion has ended.",
        AllKilledMessage = "[{mapName}] All Fire Flame Ghosts have been defeated! The flames die down.",
        GoblinPointsPerKill = 10,
        Timetable = [],
        GameServerIds = [0, 1],
        Mobs =
        [
            new(InvasionMonsters.FireFlameGhost, 10, [InvasionMaps.KanturuRuins, InvasionMaps.Aida], SpawnMapStrategy.AllMaps),
        ],
    };
}
