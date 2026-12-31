// <copyright file="OnlineGoblinPointsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns;

/// <summary>
/// Tests the Goblin Points for online time.
/// </summary>
[TestFixture]
public class OnlineGoblinPointsTest
{
    /// <summary>
    /// Points are given after each interval, until the daily limit is reached.
    /// </summary>
    [Test]
    public async Task PointsPerIntervalUpToDailyLimitAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.Account!.LoginName = "tester";
        var configuration = new OnlineGoblinPointsConfiguration { Interval = TimeSpan.FromMinutes(2), GoblinPoints = 10, DailyLimit = 15 };
        var plugIn = new OnlineGoblinPointsPlugIn();
        var day = new DateOnly(2026, 12, 30);

        var given = Enumerable.Range(0, 6).Select(_ => plugIn.AddPlayedMinute(player, configuration, day)).ToList();

        Assert.That(given, Is.EqualTo(new[] { 0, 10, 0, 5, 0, 0 }));
    }
}
