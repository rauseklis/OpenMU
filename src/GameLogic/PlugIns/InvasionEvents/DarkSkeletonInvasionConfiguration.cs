// <copyright file="DarkSkeletonInvasionConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using System.ComponentModel.DataAnnotations;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Configuration of the <see cref="DarkSkeletonInvasionPlugIn"/>.
/// </summary>
public class DarkSkeletonInvasionConfiguration : PeriodicInvasionConfiguration
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DarkSkeletonInvasionConfiguration"/> class.
    /// Inferno 500x (server 0) starts the event only at these times; a stored configuration without the values gets them too.
    /// </summary>
    public DarkSkeletonInvasionConfiguration()
    {
        this.ServerTimetable = [new TimeOnly(0, 45), new TimeOnly(4, 45), new TimeOnly(8, 45), new TimeOnly(12, 45), new TimeOnly(15, 45), new TimeOnly(20, 45)];
        this.ServerTimetableGameServerIds = [0];
    }

    /// <summary>
    /// Gets the default configuration: every day at 20:00 (server time zone) for 15 minutes,
    /// 10 Dark Mages, 10 Dark Skeletons and 2 Dark Reapers spread over Devias (the main map), plus
    /// the extra monsters in Kalima 2 to 7, on game servers 0 and 1.
    /// On game server 1 the Dark Mages have half of their strength; the Dark Skeletons and Dark Reapers
    /// instead use the <see cref="StrengthOverrides"/> (stronger on server 0, with the health unchanged).
    /// On Devias the monsters don't spawn inside the <see cref="ForbiddenSpawnZones"/>.
    /// The event ends early when both Dark Reapers of the main map are killed.
    /// </summary>
    public static DarkSkeletonInvasionConfiguration Default => new()
    {
        TaskDuration = TimeSpan.FromMinutes(15),
        PreStartMessageDelay = TimeSpan.FromSeconds(3),
        StartMessage = "[{mapName}] Dark Skeleton invasion! The light fades...",
        EndMessage = "[{mapName}] Dark Skeleton invasion has ended.",
        Timetable = [new TimeOnly(20, 0)],
        GameServerIds = [0, 1],
        WeakerGameServerIds = [1],
        WeakerStrengthPercentage = 50,
        EndWhenKilledMonsterIds = [InvasionMonsters.DarkReaper],
        Mobs =
        [
            new(InvasionMonsters.DarkMage, 10, [InvasionMaps.Devias], SpawnMapStrategy.AllMaps),
            new(InvasionMonsters.DarkSkeleton, 10, [InvasionMaps.Devias], SpawnMapStrategy.AllMaps),
            new(InvasionMonsters.DarkReaper, 2, [InvasionMaps.Devias], SpawnMapStrategy.AllMaps, announceDeath: true),
        ],
        ExtraMobs = CreateDefaultExtraMobs(),
        StrengthOverrides = CreateDefaultStrengthOverrides(),
        ForbiddenSpawnZones = CreateDefaultForbiddenZones(),
    };

    /// <summary>
    /// Gets or sets the monsters which additionally spawn on other maps (Kalima) whenever the event runs,
    /// with the count per map. They don't end the event, and their deaths aren't announced.
    /// </summary>
    /// <remarks>
    /// The <see cref="PeriodicInvasionConfiguration.Mobs"/> spawn on the main map of the run, which is one of
    /// their map ids for the daily start, or the map which a game master starts the event on.
    /// </remarks>
    [Display(Name = "Extra Monster Spawns (Kalima)", Description = "Spawn on these maps every time, count per map. They don't end the event.", Order = 12)]
    public IList<InvasionSpawnConfiguration> ExtraMobs { get; set; } = CreateDefaultExtraMobs();

    /// <summary>
    /// Gets or sets the main maps on which the monsters keep a distance to the town (safezone).
    /// </summary>
    [Display(Name = "Town Distance Map Ids", Description = "On these main maps the monsters don't spawn closer to the town than the minimum town distance.", Order = 13)]
    public IList<ushort> TownDistanceMapIds { get; set; } = [InvasionMaps.Lorencia, InvasionMaps.Noria, InvasionMaps.Elbeland];

    /// <summary>
    /// Gets or sets the minimum distance in tiles between a spawned monster and the town (safezone)
    /// on the <see cref="TownDistanceMapIds"/>.
    /// </summary>
    [Display(Name = "Minimum Town Distance", Description = "In tiles.", Order = 14)]
    public byte MinimumTownDistance { get; set; } = 20;

    /// <summary>
    /// Gets or sets the minimum distance in tiles between a spawned extra monster and the place where
    /// players enter its map (e.g. the Kalima entrance).
    /// </summary>
    [Display(Name = "Minimum Entrance Distance (Extra Maps)", Description = "In tiles.", Order = 15)]
    public byte MinimumEntranceDistance { get; set; } = 10;

    /// <summary>
    /// Gets or sets the message which is shown instead of the end message when the event ends
    /// because all Dark Reapers of the main map were killed.
    /// </summary>
    [Display(Name = "All Bosses Killed Message", Order = 16)]
    public LocalizedString AllBossesKilledMessage { get; set; } = "[{mapName}] All Dark Reapers have been defeated! The light returns.";

    /// <summary>
    /// Gets or sets the ids of the game servers on which the event runs.
    /// When empty, it runs on every game server.
    /// </summary>
    [Display(Name = "Game Server Ids", Description = "The event runs only on these game servers (empty = all).", Order = 8)]
    public IList<byte> GameServerIds { get; set; } = [];

    /// <summary>
    /// Gets or sets the monster ids which end the event early when all their spawned
    /// instances are killed. When empty, the event always runs its full duration.
    /// </summary>
    [Display(Name = "End When Killed (Monster Ids)", Description = "The event ends early when all spawned monsters of these ids are killed.", Order = 9)]
    public IList<ushort> EndWhenKilledMonsterIds { get; set; } = [];

    /// <summary>
    /// Gets or sets the ids of the game servers on which the event monsters are weaker.
    /// </summary>
    [Display(Name = "Weaker On Game Server Ids", Description = "On these game servers the event monsters have only the 'Weaker Strength' percentage of their values.", Order = 10)]
    public IList<byte> WeakerGameServerIds { get; set; } = [1];

    /// <summary>
    /// Gets or sets the percentage of health, damage, defense, attack rate and defense rate which the
    /// event monsters have on the <see cref="WeakerGameServerIds"/> (50 = half).
    /// </summary>
    [Display(Name = "Weaker Strength (%)", Description = "Health, damage, defense, attack rate and defense rate in percent of the normal values (50 = half).", Order = 11)]
    public float WeakerStrengthPercentage { get; set; } = 50;

    /// <summary>
    /// Gets or sets the per-monster, per-game-server combat strength overrides.
    /// A matching entry replaces the <see cref="WeakerStrengthPercentage"/> for that monster on that server:
    /// only damage, defense, attack rate and defense rate are scaled; the health stays unchanged.
    /// </summary>
    [Display(Name = "Strength Overrides", Description = "Per monster + game server: combat strength in percent (health is not changed). Replaces the weaker setting for these monsters.", Order = 17)]
    public IList<MonsterStrengthOverride> StrengthOverrides { get; set; } = CreateDefaultStrengthOverrides();

    /// <summary>
    /// Gets or sets the rectangles (per map) in which the event monsters must not spawn.
    /// </summary>
    [Display(Name = "Forbidden Spawn Zones", Description = "Rectangles (per map id) where the event monsters must not spawn.", Order = 18)]
    public IList<SpawnForbiddenZone> ForbiddenSpawnZones { get; set; } = CreateDefaultForbiddenZones();

    private static IList<InvasionSpawnConfiguration> CreateDefaultExtraMobs() =>
    [
        new(InvasionMonsters.DarkMage, 5, [InvasionMaps.Kalima2, InvasionMaps.Kalima3], SpawnMapStrategy.AllMaps),
        new(InvasionMonsters.DarkSkeleton, 4, [InvasionMaps.Kalima4, InvasionMaps.Kalima5], SpawnMapStrategy.AllMaps),
        new(InvasionMonsters.DarkReaper, 3, [InvasionMaps.Kalima6, InvasionMaps.Kalima7], SpawnMapStrategy.AllMaps),
    ];

    /// <summary>
    /// The default strength overrides: Dark Skeleton and Dark Reaper get +50% combat on server 0 (x500);
    /// on server 1 (x5) the skeleton stays weaker (75%) and the reaper is at full strength (100%).
    /// The health is never changed by an override.
    /// </summary>
    private static IList<MonsterStrengthOverride> CreateDefaultStrengthOverrides() =>
    [
        new(InvasionMonsters.DarkSkeleton, 0, 150),
        new(InvasionMonsters.DarkSkeleton, 1, 75),
        new(InvasionMonsters.DarkReaper, 0, 150),
        new(InvasionMonsters.DarkReaper, 1, 100),
    ];

    /// <summary>
    /// The default forbidden spawn zones: on Devias (map 2) the top-left corner
    /// (four rectangles following the diagonal) and the bottom-right corner.
    /// </summary>
    private static IList<SpawnForbiddenZone> CreateDefaultForbiddenZones() =>
    [
        new(InvasionMaps.Devias, 0, 0, 85, 95),
        new(InvasionMaps.Devias, 0, 0, 57, 105),
        new(InvasionMaps.Devias, 0, 0, 47, 144),
        new(InvasionMaps.Devias, 0, 0, 22, 173),
        new(InvasionMaps.Devias, 174, 133, 203, 177),
        new(InvasionMaps.Devias, 184, 139, 255, 255),
    ];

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
