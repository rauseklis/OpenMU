// <copyright file="FortunePouchEventConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// Configuration of the <see cref="FortunePouchEventPlugIn"/>.
/// </summary>
public class FortunePouchEventConfiguration : KillAllInvasionConfiguration
{
    /// <summary>
    /// Gets the default configuration: 10 Fortune Pouches on Lost Tower and 10 on Dungeon at the same time,
    /// on game servers 0 and 1, for 15 minutes or until all of them are broken. They walk around but never attack.
    /// There is no daily time yet; a game master starts it with /startpouch.
    /// </summary>
    public static FortunePouchEventConfiguration Default => new()
    {
        TaskDuration = TimeSpan.FromMinutes(15),
        PreStartMessageDelay = TimeSpan.FromSeconds(3),
        StartMessage = "[{mapName}] Fortune Pouches have appeared! Catch them before they get away...",
        EndMessage = "[{mapName}] The Fortune Pouches have disappeared.",
        AllKilledMessage = "[{mapName}] All Fortune Pouches have been opened!",
        GoblinPointsPerKill = 0,
        Timetable = [],
        GameServerIds = [0, 1],
        Mobs =
        [
            new(InvasionMonsters.FortunePouch, 10, [InvasionMaps.LostTower, InvasionMaps.Dungeon], SpawnMapStrategy.AllMaps),
        ],
    };
}
