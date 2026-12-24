// <copyright file="SeaWormInvasionConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// Configuration of the <see cref="SeaWormInvasionPlugIn"/>.
/// </summary>
public class SeaWormInvasionConfiguration : KillAllInvasionConfiguration
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SeaWormInvasionConfiguration"/> class.
    /// Inferno 500x (server 0) starts the event only at these times; a stored configuration without the values gets them too.
    /// </summary>
    public SeaWormInvasionConfiguration()
    {
        this.ServerTimetable = [new TimeOnly(0, 30), new TimeOnly(4, 30), new TimeOnly(8, 30), new TimeOnly(12, 30), new TimeOnly(15, 30), new TimeOnly(20, 30)];
        this.ServerTimetableGameServerIds = [0];
    }

    /// <summary>
    /// Gets the default configuration: 10 Sea Worms spread over Atlans, outside the forbidden spawn zones,
    /// on game servers 0 and 1, for 14 minutes or until all of them are killed; each kill gives the killer
    /// 10 Goblin Points. There is no daily time yet; a game master starts it with /startseaworm.
    /// </summary>
    public static SeaWormInvasionConfiguration Default => new()
    {
        TaskDuration = TimeSpan.FromMinutes(14),
        PreStartMessageDelay = TimeSpan.FromSeconds(3),
        StartMessage = "[{mapName}] Sea Worm invasion! The deep waters stir...",
        EndMessage = "[{mapName}] Sea Worm invasion has ended.",
        AllKilledMessage = "[{mapName}] All Sea Worms have been defeated! The waters are calm again.",
        GoblinPointsPerKill = 10,
        Timetable = [],
        GameServerIds = [0, 1],
        Mobs =
        [
            new(InvasionMonsters.SeaWorm, 10, [InvasionMaps.Atlans], SpawnMapStrategy.AllMaps),
        ],
        ForbiddenSpawnZones = CreateDefaultForbiddenZones(),
    };

    /// <summary>
    /// The default forbidden spawn zones on Atlans (map 7), as the owner drew them on the map: the area around
    /// the town (top left), the big area in the middle of the left side and the area in the bottom left corner.
    /// The rectangles overlap; together they cover exactly these areas and no other walkable tile.
    /// </summary>
    private static IList<SpawnForbiddenZone> CreateDefaultForbiddenZones() =>
    [
        new(InvasionMaps.Atlans, 0, 0, 73, 73),
        new(InvasionMaps.Atlans, 0, 0, 71, 75),
        new(InvasionMaps.Atlans, 0, 0, 86, 59),
        new(InvasionMaps.Atlans, 0, 0, 99, 47),
        new(InvasionMaps.Atlans, 20, 0, 69, 76),
        new(InvasionMaps.Atlans, 21, 0, 68, 77),
        new(InvasionMaps.Atlans, 23, 0, 68, 78),
        new(InvasionMaps.Atlans, 26, 0, 68, 79),
        new(InvasionMaps.Atlans, 28, 0, 68, 80),
        new(InvasionMaps.Atlans, 48, 107, 80, 255),
        new(InvasionMaps.Atlans, 43, 114, 82, 255),
        new(InvasionMaps.Atlans, 43, 115, 83, 255),
        new(InvasionMaps.Atlans, 42, 116, 85, 255),
        new(InvasionMaps.Atlans, 42, 117, 88, 255),
        new(InvasionMaps.Atlans, 41, 118, 91, 255),
        new(InvasionMaps.Atlans, 39, 119, 94, 255),
        new(InvasionMaps.Atlans, 39, 120, 96, 191),
        new(InvasionMaps.Atlans, 36, 121, 97, 189),
        new(InvasionMaps.Atlans, 36, 121, 103, 172),
        new(InvasionMaps.Atlans, 36, 121, 104, 145),
        new(InvasionMaps.Atlans, 36, 121, 105, 138),
        new(InvasionMaps.Atlans, 0, 133, 95, 255),
        new(InvasionMaps.Atlans, 0, 180, 98, 186),
        new(InvasionMaps.Atlans, 0, 195, 101, 255),
        new(InvasionMaps.Atlans, 0, 211, 102, 212),
    ];
}
