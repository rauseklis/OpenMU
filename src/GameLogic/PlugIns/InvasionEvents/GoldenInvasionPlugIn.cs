// <copyright file="GoldenInvasionPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.Runtime.InteropServices;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Enables the Golden Invasion feature.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.GoldenInvasionPlugIn_Name), Description = nameof(PlugInResources.GoldenInvasionPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("06D18A9E-2919-4C17-9DBC-6E4F7756495C")]
public sealed class GoldenInvasionPlugIn : SimpleInvasionPlugIn
{
    /// <summary>
    /// How often a random walkable tile is re-sampled while trying to avoid a
    /// forbidden spawn zone before the attempt is given up.
    /// </summary>
    private const int MaxSpawnAttempts = 50;

    /// <summary>
    /// Rectangular areas (inclusive, server coordinates 0–255) in which the invasion
    /// monsters of this event must not spawn, per map. Within such a map, a randomly
    /// sampled walkable tile that falls inside any of these rectangles is rejected and
    /// re-sampled. Maps not listed here keep spawning everywhere walkable.
    /// The zones were drawn on the Atlans and Tarkan terrain and cover the town /
    /// starting areas and the stretches next to them.
    /// </summary>
    private static readonly IReadOnlyDictionary<ushort, (byte X1, byte Y1, byte X2, byte Y2)[]> ForbiddenSpawnZones =
        new Dictionary<ushort, (byte X1, byte Y1, byte X2, byte Y2)[]>
        {
            [InvasionMaps.Atlans] =
            [
                (29, 0, 92, 15),
                (12, 16, 96, 31),
                (11, 32, 97, 47),
                (13, 48, 88, 63),
                (12, 64, 70, 79),
                (12, 80, 50, 95),
                (13, 96, 45, 111),
                (12, 112, 49, 127),
                (12, 128, 41, 143),
            ],
            [InvasionMaps.Tarkan] =
            [
                (97, 0, 147, 15),
                (78, 16, 159, 31),
                (67, 32, 167, 47),
                (59, 48, 167, 63),
                (59, 64, 173, 79),
                (63, 80, 215, 95),
                (70, 96, 221, 111),
                (128, 112, 221, 127),
                (132, 128, 210, 143),
                (134, 144, 188, 159),
                (142, 160, 173, 175),
            ],
        };

    /// <summary>
    /// Initializes a new instance of the <see cref="GoldenInvasionPlugIn"/> class.
    /// </summary>
    public GoldenInvasionPlugIn()
        : base(() => InvasionConfigurationDefaults.Golden)
    {
    }

    /// <inheritdoc />
    protected override MapEventType? EventType => MapEventType.GoldenDragonInvasion;

    /// <inheritdoc />
    protected override ushort? AnnouncedMonsterId => InvasionMonsters.GoldenDragon;

    /// <inheritdoc />
    protected override IReadOnlyList<ushort>? EventDisplayMapIds => [InvasionMaps.Lorencia, InvasionMaps.Noria, InvasionMaps.Devias];

    /// <inheritdoc />
    protected override IReadOnlyList<TimeOnly>? DefaultServerStartTimes { get; } = [new(0, 15), new(4, 15), new(8, 15), new(12, 15), new(16, 15), new(20, 15)];

    /// <inheritdoc />
    protected override Point? GetRandomSpawnCoordinate(GameMap gameMap)
    {
        if (!ForbiddenSpawnZones.TryGetValue(gameMap.MapId, out var zones))
        {
            return base.GetRandomSpawnCoordinate(gameMap);
        }

        for (var attempt = 0; attempt < MaxSpawnAttempts; attempt++)
        {
            if (gameMap.Terrain.RandomWalkableCoordinate is not { } candidate)
            {
                // The map has no walkable tile at all.
                return null;
            }

            if (!IsInsideForbiddenZone(candidate, zones))
            {
                return candidate;
            }
        }

        // The forbidden zones happened to cover every sampled tile: rather than
        // skipping the monster entirely, fall back to any walkable coordinate so
        // the invasion still spawns its configured amount.
        return gameMap.Terrain.RandomWalkableCoordinate;
    }

    /// <summary>
    /// Determines whether the given point lies inside any of the forbidden rectangles.
    /// </summary>
    /// <param name="point">The candidate spawn point.</param>
    /// <param name="zones">The forbidden rectangles of the map.</param>
    /// <returns><c>true</c> when the point is inside a forbidden zone; otherwise, <c>false</c>.</returns>
    private static bool IsInsideForbiddenZone(Point point, (byte X1, byte Y1, byte X2, byte Y2)[] zones)
    {
        foreach (var (x1, y1, x2, y2) in zones)
        {
            if (point.X >= x1 && point.X <= x2 && point.Y >= y1 && point.Y <= y2)
            {
                return true;
            }
        }

        return false;
    }
}
