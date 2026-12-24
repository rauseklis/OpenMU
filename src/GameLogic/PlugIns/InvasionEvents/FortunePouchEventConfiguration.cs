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
    /// The other ordinary maps with 5 pouches each: Lorencia, Noria, Devias, Elbeland (outside the towns), Atlans, Tarkan,
    /// Icarus, Aida, Kanturu Ruins, Swamp of Calmness, Raklion, Vulcanus, Karutan 1 and 2 and Valley of Loren.
    /// </summary>
    private static readonly ushort[] OtherMaps =
    [
        InvasionMaps.Lorencia, InvasionMaps.Noria, InvasionMaps.Devias, InvasionMaps.Elbeland, InvasionMaps.Atlans,
        InvasionMaps.Tarkan, InvasionMaps.Icarus, InvasionMaps.Aida, InvasionMaps.KanturuRuins, InvasionMaps.SwampOfCalmness,
        InvasionMaps.Raklion, InvasionMaps.Vulcanus, InvasionMaps.Karutan1, InvasionMaps.Karutan2, InvasionMaps.ValleyOfLoren,
    ];

    /// <summary>
    /// Initializes a new instance of the <see cref="FortunePouchEventConfiguration"/> class.
    /// Inferno 500x (server 0) starts the event only at these times; a stored configuration without the values gets them too.
    /// </summary>
    public FortunePouchEventConfiguration()
    {
        this.ServerTimetable = [new TimeOnly(0, 15), new TimeOnly(4, 15), new TimeOnly(8, 15), new TimeOnly(12, 15), new TimeOnly(15, 15), new TimeOnly(20, 15)];
        this.ServerTimetableGameServerIds = [0];
    }

    /// <summary>
    /// Gets the default configuration: at the same time 10 Fortune Pouches on Lost Tower and on Dungeon (spread over all
    /// floors) and 5 on every other ordinary map, on game servers 0 and 1, for 10 minutes or until all of them are broken.
    /// They walk around but never attack. The messages don't name the maps. There is no daily time yet; a game master
    /// starts it with /startpouch.
    /// </summary>
    public static FortunePouchEventConfiguration Default => new()
    {
        TaskDuration = TimeSpan.FromMinutes(10),
        PreStartMessageDelay = TimeSpan.FromSeconds(3),
        StartMessage = "Fortune Pouch invasion!",
        EndMessage = "Fortune Pouch invasion has ended.",
        AllKilledMessage = "Fortune Pouch invasion has ended.",
        GoblinPointsPerKill = 0,
        Timetable = [],
        GameServerIds = [0, 1],
        Mobs =
        [
            new(InvasionMonsters.FortunePouch, 10, [InvasionMaps.LostTower, InvasionMaps.Dungeon], SpawnMapStrategy.AllMaps),
            new(InvasionMonsters.FortunePouch, 5, [.. OtherMaps], SpawnMapStrategy.AllMaps),
        ],
    };
}
