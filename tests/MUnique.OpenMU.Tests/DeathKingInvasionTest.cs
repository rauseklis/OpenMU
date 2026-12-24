// <copyright file="DeathKingInvasionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// Tests the configuration of the <see cref="DeathKingInvasionPlugIn"/>.
/// </summary>
[TestFixture]
public class DeathKingInvasionTest
{
    /// <summary>
    /// One Death King and 10 Death Bones in Dungeon, on both servers, at 17:30 and 22:30 for 15 minutes.
    /// </summary>
    [Test]
    public void DefaultConfiguration()
    {
        var config = DeathKingInvasionConfiguration.Default;

        Assert.That(config.Timetable, Is.EqualTo(new[] { new TimeOnly(17, 30), new TimeOnly(22, 30) }));
        Assert.That(config.GameServerIds, Is.Empty);
        Assert.That(config.TaskDuration, Is.EqualTo(TimeSpan.FromMinutes(15)));
        Assert.That(config.Mobs.Select(m => ((int)m.MonsterId, (int)m.Count)), Is.EqualTo(new[] { (55, 1), (56, 10) }));
        Assert.That(config.Mobs.All(m => m.MapIds.SequenceEqual(new ushort[] { 1 }) && m.IsSpawnOnAllMaps), Is.True);
    }
}
