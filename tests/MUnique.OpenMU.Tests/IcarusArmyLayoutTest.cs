// <copyright file="IcarusArmyLayoutTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// Tests the <see cref="IcarusArmyLayout"/>.
/// </summary>
[TestFixture]
public class IcarusArmyLayoutTest
{
    private static readonly short[] Types = [1116, 1117, 1114];

    /// <summary>
    /// Angels only stand on walkable tiles.
    /// </summary>
    [Test]
    public void OnlyWalkableTiles()
    {
        var army = IcarusArmyLayout.Build((x, y) => x != 14, 10, 10, 19, 19, 1, Types);

        Assert.That(army.Any(a => a.X == 14), Is.False);
        Assert.That(army, Is.Not.Empty);
    }

    /// <summary>
    /// With a spacing of 2, an open 10x10 area gets 25 angels on a regular grid.
    /// </summary>
    [Test]
    public void SpacingGrid()
    {
        var army = IcarusArmyLayout.Build((_, _) => true, 10, 10, 19, 19, 2, Types);

        Assert.That(army, Has.Count.EqualTo(25));
        Assert.That(army.All(a => (a.X - 10) % 2 == 0 && (a.Y - 10) % 2 == 0), Is.True);
        Assert.That(army.Select(a => (a.X, a.Y)).Distinct().Count(), Is.EqualTo(25));
    }

    /// <summary>
    /// The first monster numbers stand in the front (small y), the last ones in the back.
    /// </summary>
    [Test]
    public void FrontRowsUseFrontTypes()
    {
        var army = IcarusArmyLayout.Build((_, _) => true, 10, 10, 19, 19, 2, Types);

        Assert.That(army.Where(a => a.Y == 10).All(a => a.MonsterNumber == 1116), Is.True);
        Assert.That(army.Where(a => a.Y == 18).All(a => a.MonsterNumber == 1114), Is.True);
    }

    /// <summary>
    /// An army needs at least one type.
    /// </summary>
    [Test]
    public void EmptyTypes_Throws()
    {
        Assert.Throws<ArgumentException>(() => IcarusArmyLayout.Build((_, _) => true, 0, 0, 5, 5, 2, []));
    }

    /// <summary>
    /// A big army is thinned out evenly to the maximum; a small one is untouched.
    /// </summary>
    [Test]
    public void Limit_ThinsOutEvenly()
    {
        var army = IcarusArmyLayout.Build((_, _) => true, 0, 0, 39, 39, 2, Types);
        Assert.That(army, Has.Count.EqualTo(400));

        var limited = IcarusArmyLayout.Limit(army, 150);

        Assert.That(limited, Has.Count.EqualTo(150));
        Assert.That(limited.Select(a => (a.X, a.Y)).Distinct().Count(), Is.EqualTo(150));
        Assert.That(limited.Min(a => a.Y), Is.EqualTo(0));
        Assert.That(limited.Max(a => a.Y), Is.GreaterThanOrEqualTo(36), "reaches the back ranks");
        Assert.That(IcarusArmyLayout.Limit(army, 0), Is.SameAs(army));
        Assert.That(IcarusArmyLayout.Limit(army, 1000), Is.SameAs(army));
    }
}
