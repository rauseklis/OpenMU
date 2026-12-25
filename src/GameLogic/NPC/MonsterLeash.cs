// <copyright file="MonsterLeash.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.NPC;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Keeps map monsters near the place where they spawn. Monsters walk around
/// freely inside their spawn area, but they don't wander out of it for good.
/// </summary>
internal static class MonsterLeash
{
    /// <summary>
    /// How far (in tiles) a monster which spawns on a single tile may wander away from it.
    /// </summary>
    public const int PointRadius = 4;

    /// <summary>
    /// How far (in tiles) a monster may follow a player beyond its leash area.
    /// </summary>
    public const int ChaseExtra = 5;

    /// <summary>
    /// Determines whether the leash applies to monsters of the specified spawn area.
    /// Only the monsters which are always on the map are leashed. Event, invasion and summoned
    /// monsters are not, because they have to walk to places far from where they spawned.
    /// </summary>
    /// <param name="area">The spawn area.</param>
    /// <returns><c>true</c> if the monsters of the area are leashed.</returns>
    public static bool AppliesTo(MonsterSpawnArea area) => area.SpawnTrigger == SpawnTrigger.Automatic;

    /// <summary>
    /// Determines whether the point is inside the leash area, enlarged by <paramref name="extra"/> tiles.
    /// </summary>
    /// <param name="area">The spawn area.</param>
    /// <param name="point">The point.</param>
    /// <param name="extra">The extra tiles around the leash area.</param>
    /// <returns><c>true</c> if the point is inside.</returns>
    public static bool IsInside(MonsterSpawnArea area, Point point, int extra = 0)
    {
        var (minX, minY, maxX, maxY) = GetBounds(area, extra);
        return point.X >= minX && point.X <= maxX && point.Y >= minY && point.Y <= maxY;
    }

    /// <summary>
    /// Gets the nearest point of the leash area to the specified point.
    /// </summary>
    /// <param name="area">The spawn area.</param>
    /// <param name="point">The point.</param>
    /// <returns>The nearest point inside the leash area.</returns>
    public static Point Clamp(MonsterSpawnArea area, Point point)
    {
        var (minX, minY, maxX, maxY) = GetBounds(area, 0);
        return new Point((byte)Math.Clamp((int)point.X, minX, maxX), (byte)Math.Clamp((int)point.Y, minY, maxY));
    }

    private static (int MinX, int MinY, int MaxX, int MaxY) GetBounds(MonsterSpawnArea area, int extra)
    {
        var grow = (area.IsPoint() ? PointRadius : 0) + extra;
        return (
            Math.Max(0, Math.Min(area.X1, area.X2) - grow),
            Math.Max(0, Math.Min(area.Y1, area.Y2) - grow),
            Math.Min(255, Math.Max(area.X1, area.X2) + grow),
            Math.Min(255, Math.Max(area.Y1, area.Y2) + grow));
    }
}
