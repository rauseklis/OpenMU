// <copyright file="EventsChatCommandTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

/// <summary>
/// Tests the command /events.
/// </summary>
[TestFixture]
public class EventsChatCommandTest
{
    /// <summary>
    /// The time to wait also goes over midnight.
    /// </summary>
    [Test]
    public void WaitsForTheNextStartAlsoOverMidnight()
    {
        TimeOnly[] times = [new(1, 0), new(13, 0)];

        Assert.That(EventsChatCommandPlugIn.GetWait(times, new TimeOnly(12, 30)), Is.EqualTo(TimeSpan.FromMinutes(30)));
        Assert.That(EventsChatCommandPlugIn.GetWait(times, new TimeOnly(23, 0)), Is.EqualTo(TimeSpan.FromHours(2)));
    }
}
