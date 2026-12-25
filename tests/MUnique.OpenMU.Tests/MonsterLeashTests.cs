// <copyright file="MonsterLeashTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Pathfinding;
using MonsterSpawnArea = MUnique.OpenMU.Persistence.BasicModel.MonsterSpawnArea;

/// <summary>
/// Tests that map monsters are kept near the place where they spawn.
/// </summary>
[TestFixture]
public class MonsterLeashTests
{
    /// <summary>
    /// A monster in an area may walk anywhere inside it, but not outside.
    /// </summary>
    [Test]
    public void AreaIsTheLeash()
    {
        var area = Create(100, 100, 120, 130);
        Assert.That(MonsterLeash.IsInside(area, new Point(100, 100)), Is.True);
        Assert.That(MonsterLeash.IsInside(area, new Point(120, 130)), Is.True);
        Assert.That(MonsterLeash.IsInside(area, new Point(121, 130)), Is.False);
        Assert.That(MonsterLeash.IsInside(area, new Point(110, 99)), Is.False);
    }

    /// <summary>
    /// A monster on a single tile may roam a few tiles around it.
    /// </summary>
    [Test]
    public void PointAllowsSmallRadius()
    {
        var area = Create(50, 60, 50, 60);
        Assert.That(MonsterLeash.IsInside(area, new Point(54, 56)), Is.True);
        Assert.That(MonsterLeash.IsInside(area, new Point(55, 60)), Is.False);
    }

    /// <summary>
    /// Chasing a player may go a bit beyond the area.
    /// </summary>
    [Test]
    public void ChaseGoesSlightlyBeyond()
    {
        var area = Create(100, 100, 120, 130);
        Assert.That(MonsterLeash.IsInside(area, new Point(125, 100), MonsterLeash.ChaseExtra), Is.True);
        Assert.That(MonsterLeash.IsInside(area, new Point(126, 100), MonsterLeash.ChaseExtra), Is.False);
    }

    /// <summary>
    /// The way back leads to the nearest point of the area.
    /// </summary>
    [Test]
    public void ClampFindsNearestPoint()
    {
        var area = Create(100, 100, 120, 130);
        Assert.That(MonsterLeash.Clamp(area, new Point(140, 90)), Is.EqualTo(new Point(120, 100)));
        Assert.That(MonsterLeash.Clamp(area, new Point(110, 110)), Is.EqualTo(new Point(110, 110)));
    }

    /// <summary>
    /// Only the monsters which are always on the map are leashed.
    /// </summary>
    [Test]
    public void OnlyAutomaticSpawnsAreLeashed()
    {
        var area = Create(1, 1, 5, 5);
        Assert.That(MonsterLeash.AppliesTo(area), Is.True);
        area.SpawnTrigger = SpawnTrigger.AutomaticDuringEvent;
        Assert.That(MonsterLeash.AppliesTo(area), Is.False);
        area.SpawnTrigger = SpawnTrigger.OnceAtEventStart;
        Assert.That(MonsterLeash.AppliesTo(area), Is.False);
    }

    /// <summary>
    /// The monsters of large areas stay away from small clusters, the cluster itself and points are not affected.
    /// </summary>
    [Test]
    public void LargeAreasKeepOffClusters()
    {
        var map = new Moq.Mock<GameMapDefinition> { CallBase = true };
        var cluster = Area(100, 100, 106, 106);
        cluster.MonsterDefinition = new MonsterDefinition { ObjectKind = NpcObjectKind.Monster };
        map.Setup(m => m.MonsterSpawns).Returns(new List<MonsterSpawnArea> { cluster });
        var large = Area(10, 10, 200, 200);

        Assert.That(SpotZone.IsKeptFree(map.Object, large, new Point(110, 103)), Is.True);
        Assert.That(SpotZone.IsKeptFree(map.Object, large, new Point(111, 103)), Is.False);
        Assert.That(SpotZone.IsKeptFree(map.Object, cluster, new Point(103, 103)), Is.False);
        Assert.That(SpotZone.IsKeptFree(map.Object, Area(103, 103, 103, 103), new Point(103, 103)), Is.False);
    }

    private static MonsterSpawnArea Create(byte x1, byte y1, byte x2, byte y2)
    {
        return new MonsterSpawnArea { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, SpawnTrigger = SpawnTrigger.Automatic };
    }
}

