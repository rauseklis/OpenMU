// <copyright file="SpotZone.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.NPC;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Keeps the monsters of large spawn areas out of the small monster clusters,
/// so that a cluster stays at its configured size.
/// </summary>
internal static class SpotZone
{
    /// <summary>
    /// How many tiles around a cluster are kept free.
    /// </summary>
    public const int Margin = 4;

    /// <summary>
    /// The largest width and height (difference of the coordinates) of a cluster.
    /// </summary>
    public const int ClusterSize = 6;

    /// <summary>
    /// Determines whether monsters of the specified area have to stay away from the point.
    /// </summary>
    /// <param name="map">The map definition.</param>
    /// <param name="area">The spawn area of the monster.</param>
    /// <param name="point">The point.</param>
    /// <returns><c>true</c> if the area is large and the point belongs to a cluster.</returns>
    public static bool IsKeptFree(GameMapDefinition map, MonsterSpawnArea area, Point point)
        => area.SpawnTrigger == SpawnTrigger.Automatic
           && !area.IsPoint()
           && !IsSmall(area)
           && map.MonsterSpawns.Any(cluster => IsCluster(cluster)
               && point.X >= cluster.X1 - Margin && point.X <= cluster.X2 + Margin
               && point.Y >= cluster.Y1 - Margin && point.Y <= cluster.Y2 + Margin);

    private static bool IsCluster(MonsterSpawnArea area)
        => area.SpawnTrigger == SpawnTrigger.Automatic
           && area.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster
           && !area.IsPoint()
           && IsSmall(area);

    private static bool IsSmall(MonsterSpawnArea area)
        => area.X2 - area.X1 <= ClusterSize && area.Y2 - area.Y1 <= ClusterSize;
}
