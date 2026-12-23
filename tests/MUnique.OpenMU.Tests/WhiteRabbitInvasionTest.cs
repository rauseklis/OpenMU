// <copyright file="WhiteRabbitInvasionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// Tests the configuration of the <see cref="WhiteRabbitInvasionPlugIn"/>.
/// </summary>
[TestFixture]
public class WhiteRabbitInvasionTest
{
    /// <summary>
    /// 10 rabbits each in Lorencia, Noria, Devias and Elbeland, on both servers (empty = all), 6 times a day (and by GM command).
    /// </summary>
    [Test]
    public void DefaultConfiguration()
    {
        var config = WhiteRabbitInvasionConfiguration.Default;

        Assert.That(config.Timetable, Is.EqualTo(new[] { new TimeOnly(2, 30), new TimeOnly(6, 30), new TimeOnly(11, 30), new TimeOnly(16, 30), new TimeOnly(21, 30), new TimeOnly(23, 30) }));
        Assert.That(config.GameServerIds, Is.Empty);
        Assert.That(config.TaskDuration, Is.EqualTo(TimeSpan.FromMinutes(15)));
        var rabbits = config.Mobs.Single();
        Assert.That(rabbits.MonsterId, Is.EqualTo(413));
        Assert.That(rabbits.Count, Is.EqualTo(10));
        Assert.That(rabbits.MapIds, Is.EqualTo(new ushort[] { 0, 3, 2, 51 }));
        Assert.That(rabbits.IsSpawnOnAllMaps, Is.True);
    }
}
