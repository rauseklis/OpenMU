// <copyright file="ServerStartTimesTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Globalization;
using Moq;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.GameLogic.PlugIns.JewelRain;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

/// <summary>
/// Tests the event times of both game servers.
/// </summary>
[TestFixture]
public class ServerStartTimesTest
{
    /// <summary>
    /// Every event of the agreed table starts at its times on both servers.
    /// </summary>
    /// <param name="serverId">The game server.</param>
    [TestCase(0)]
    [TestCase(1)]
    public void TimesOfTheTable(byte serverId)
    {
        var server = Server(serverId);
        Assert.That(Text(new DevilSquareStartPlugIn().GetStartTimes(server)), Is.EqualTo("01:00 03:00 05:00 07:00 09:00 11:00 13:00 15:00 17:00 19:00 21:00 23:00"));
        Assert.That(Text(new ChaosCastleStartPlugIn().GetStartTimes(server)), Is.EqualTo("01:30 05:30 09:30 13:30 17:30 21:30"));
        Assert.That(Text(new IllusionTempleStartPlugIn().GetStartTimes(server)), Is.EqualTo("01:45 07:45 13:45 19:45"));
        Assert.That(Text(new HappyHourPlugIn().GetStartTimes(server)), Is.EqualTo("01:05 07:05 13:05 19:05"));
        Assert.That(Text(new GoldenInvasionPlugIn().GetStartTimes(server)), Is.EqualTo("00:15 04:15 08:15 12:15 16:15 20:15"));
        Assert.That(Text(new RedDragonInvasionPlugIn().GetStartTimes(server)), Is.EqualTo("02:15 06:15 10:15 14:15 18:15 22:15"));
        Assert.That(Text(new WhiteWizardInvasionPlugIn().GetStartTimes(server)), Is.EqualTo("02:45 06:45 10:45 14:45 18:45 23:45"));
        Assert.That(Text(new FortunePouchEventPlugIn().GetStartTimes(server)), Is.EqualTo("01:15 05:15 09:15 13:15 17:15 21:15"));
        Assert.That(Text(new FireFlameGhostInvasionPlugIn().GetStartTimes(server)), Is.EqualTo("11:15 15:15 19:15"));
        Assert.That(Text(new SeaWormInvasionPlugIn().GetStartTimes(server)), Is.EqualTo("00:30 04:30 08:30 12:30 15:30 20:30"));
        Assert.That(Text(new DarkSkeletonInvasionPlugIn().GetStartTimes(server)), Is.EqualTo("00:45 04:45 08:45 12:45 15:45 20:45"));
        Assert.That(Text(new DeathKingInvasionPlugIn().GetStartTimes(server)), Is.EqualTo("17:45 22:45"));
    }

    /// <summary>
    /// A server which is not listed for the own start times keeps the timetable of the configuration.
    /// </summary>
    [Test]
    public void OtherServerKeepsTheTimetable()
    {
        var plugIn = new ChaosCastleStartPlugIn { Configuration = new() { Timetable = [new TimeOnly(3, 0)], ServerTimetableGameServerIds = [0] } };

        Assert.That(Text(plugIn.GetStartTimes(Server(1))), Is.EqualTo("03:00"));
    }

    /// <summary>
    /// The jewel rain has no scheduled start where it is turned off, but a game master can still start it.
    /// </summary>
    [Test]
    public void JewelRainWithoutSchedule()
    {
        var config = JewelRainConfiguration.Default;
        var wednesday = new DateTime(2026, 12, 23, 21, 0, 0);

        Assert.That(config.ServerIdsWithoutSchedule, Is.EqualTo(new byte[] { 0, 1 }));
        Assert.That(new JewelRainScheduler().Advance(config, wednesday, false), Is.Empty);

        var forced = new JewelRainScheduler();
        forced.RequestForceStart();
        Assert.That(forced.Advance(config, wednesday, false), Is.Not.Empty);
    }

    private static IGameContext Server(byte id)
    {
        var context = new Mock<IGameServerContext>();
        context.SetupGet(c => c.Id).Returns(id);
        return context.Object;
    }

    private static string Text(IEnumerable<TimeOnly> times) => string.Join(' ', times.Select(t => t.ToString("HH:mm", CultureInfo.InvariantCulture)));
}
