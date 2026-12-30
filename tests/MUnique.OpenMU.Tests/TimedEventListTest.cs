// <copyright file="TimedEventListTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

/// <summary>
/// Tests the <see cref="TimedEventList"/> helper used by the event window.
/// </summary>
[TestFixture]
public class TimedEventListTest
{
    /// <summary>
    /// The time to wait also goes over midnight.
    /// </summary>
    [Test]
    public void WaitsForTheNextStartAlsoOverMidnight()
    {
        TimeOnly[] times = [new(1, 0), new(13, 0)];

        Assert.That(TimedEventList.GetWait(times, new TimeOnly(12, 30)), Is.EqualTo(TimeSpan.FromMinutes(30)));
        Assert.That(TimedEventList.GetWait(times, new TimeOnly(23, 0)), Is.EqualTo(TimeSpan.FromHours(2)));
    }

    /// <summary>
    /// The wait is zero exactly at a start time.
    /// </summary>
    [Test]
    public void WaitIsZeroAtAStartTime()
    {
        TimeOnly[] times = [new(1, 0), new(13, 0)];

        Assert.That(TimedEventList.GetWait(times, new TimeOnly(13, 0)), Is.EqualTo(TimeSpan.Zero));
    }

    /// <summary>
    /// The display name splits the camel case words and strips the plugin suffix.
    /// </summary>
    [Test]
    public void DisplayNameSplitsCamelCaseAndStripsSuffix()
    {
        Assert.That(TimedEventList.GetDisplayName(typeof(BloodCastleStartPlugIn)), Is.EqualTo("Blood Castle"));
    }

    /// <summary>
    /// Every timed event has a name which fits into the 32 bytes of the message.
    /// </summary>
    [Test]
    public void AllEventNamesFitIntoTheMessage()
    {
        var names = typeof(TimedEventList).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(ITimedEventPlugIn).IsAssignableFrom(type))
            .Select(TimedEventList.GetDisplayName)
            .OrderBy(name => name)
            .ToList();
        TestContext.Out.WriteLine("EVENT NAMES: " + string.Join(" | ", names));

        Assert.That(names, Is.Not.Empty);
        Assert.That(names.Where(name => System.Text.Encoding.UTF8.GetByteCount(name) > 31), Is.Empty);
    }

    private sealed class BloodCastleStartPlugIn
    {
    }
}
