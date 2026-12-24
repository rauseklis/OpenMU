// <copyright file="ExtraInvasionTimesTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Text.Json;
using System.Text.Json.Nodes;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// Tests the own start times of Inferno 500x (server 0).
/// </summary>
[TestFixture]
public class ExtraInvasionTimesTest
{
    /// <summary>
    /// On server 0 Fortune Pouch starts at :15, Sea Worm at :30 and the Dark Skeletons at :45, six times a day.
    /// </summary>
    [Test]
    public void DefaultTimes()
    {
        AssertTimes(FortunePouchEventConfiguration.Default.ServerTimetable, "00:15", "04:15", "08:15", "12:15", "15:15", "20:15");
        AssertTimes(SeaWormInvasionConfiguration.Default.ServerTimetable, "00:30", "04:30", "08:30", "12:30", "15:30", "20:30");
        AssertTimes(DarkSkeletonInvasionConfiguration.Default.ServerTimetable, "00:45", "04:45", "08:45", "12:45", "15:45", "20:45");
        Assert.That(FortunePouchEventConfiguration.Default.ServerTimetableGameServerIds, Is.EqualTo(new byte[] { 0 }));
        Assert.That(SeaWormInvasionConfiguration.Default.ServerTimetableGameServerIds, Is.EqualTo(new byte[] { 0 }));
        Assert.That(DarkSkeletonInvasionConfiguration.Default.ServerTimetableGameServerIds, Is.EqualTo(new byte[] { 0 }));
    }

    /// <summary>
    /// A configuration which was saved before these values existed gets them when it is loaded.
    /// </summary>
    [Test]
    public void StoredConfigurationWithoutTheValuesGetsThem()
    {
        var json = (JsonObject)JsonSerializer.SerializeToNode(SeaWormInvasionConfiguration.Default)!;
        json.Remove(nameof(SeaWormInvasionConfiguration.ServerTimetable));
        json.Remove(nameof(SeaWormInvasionConfiguration.ServerTimetableGameServerIds));

        var loaded = json.Deserialize<SeaWormInvasionConfiguration>()!;

        Assert.That(loaded.ServerTimetable, Has.Count.EqualTo(6));
        Assert.That(loaded.ServerTimetableGameServerIds, Is.EqualTo(new byte[] { 0 }));
    }

    private static void AssertTimes(IList<TimeOnly> times, params string[] expected)
        => Assert.That(times.Select(t => t.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)), Is.EqualTo(expected));
}
