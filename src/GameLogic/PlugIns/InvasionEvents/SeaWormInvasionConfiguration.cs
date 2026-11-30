// <copyright file="SeaWormInvasionConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.ComponentModel.DataAnnotations;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Configuration of the <see cref="SeaWormInvasionPlugIn"/>.
/// </summary>
public class SeaWormInvasionConfiguration : PeriodicInvasionConfiguration
{
    /// <summary>
    /// Gets the default configuration: 10 Sea Worms spread over Atlans, outside the <see cref="ForbiddenSpawnZones"/>,
    /// on game servers 0 and 1, for 15 minutes or until all of them are killed. There is no daily time yet;
    /// a game master starts it with /startseaworm.
    /// </summary>
    public static SeaWormInvasionConfiguration Default => new()
    {
        TaskDuration = TimeSpan.FromMinutes(15),
        PreStartMessageDelay = TimeSpan.FromSeconds(3),
        StartMessage = "[{mapName}] Sea Worm invasion! The deep waters stir...",
        EndMessage = "[{mapName}] Sea Worm invasion has ended.",
        Timetable = [],
        GameServerIds = [0, 1],
        Mobs =
        [
            new(InvasionMonsters.SeaWorm, 10, [InvasionMaps.Atlans], SpawnMapStrategy.AllMaps),
        ],
        ForbiddenSpawnZones = CreateDefaultForbiddenZones(),
    };

    /// <summary>
    /// Gets or sets the ids of the game servers on which the event runs.
    /// When empty, it runs on every game server.
    /// </summary>
    [Display(Name = "Game Server Ids", Description = "The event runs only on these game servers (empty = all).", Order = 8)]
    public IList<byte> GameServerIds { get; set; } = [];

    /// <summary>
    /// Gets or sets the message which is shown instead of the end message when the event ends
    /// because all Sea Worms were killed.
    /// </summary>
    [Display(Name = "All Killed Message", Order = 9)]
    public LocalizedString AllKilledMessage { get; set; } = "[{mapName}] All Sea Worms have been defeated! The waters are calm again.";

    /// <summary>
    /// Gets or sets the Goblin Points which the killer of an event monster gets for each kill.
    /// </summary>
    [Display(Name = "Goblin Points Per Kill", Description = "The killer gets these Goblin Points (Cash Shop) for each killed event monster. 0 = none.", Order = 10)]
    public int GoblinPointsPerKill { get; set; } = 10;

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
    public IList<SpawnForbiddenZone> ForbiddenSpawnZones { get; set; } = CreateDefaultForbiddenZones();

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
