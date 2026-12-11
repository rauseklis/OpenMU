// <copyright file="MuHelperOutOfMoneyTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Reflection;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuHelper;

/// <summary>
/// Tests the MU Helper of a player who can't pay for it anymore.
/// </summary>
[TestFixture]
public class MuHelperOutOfMoneyTests
{
    /// <summary>
    /// When the Zen runs out, the helper stops completely: a later stop (as done on logout) returns and the helper
    /// can be started again.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RunningOutOfZenStopsTheHelperAsync()
    {
        var gameContext = GameContextTestHelper.CreateGameContext();
        var player = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        player.Attributes![Stats.Level] = 100;
        var helper = player.MuHelper;
        var configurationField = typeof(MuHelper).GetField("_configuration", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var configuration = (MuHelperConfiguration)configurationField.GetValue(helper)!;
        configuration.PayInterval = TimeSpan.FromMilliseconds(100);

        // Enough for the start, but not for the first payment after it.
        var cost = MuHelperZenCostCalculator.Calculate(player, configuration, DateTime.UtcNow);
        Assert.That(cost, Is.GreaterThan(0));
        Assert.That(player.TryAddMoney(cost), Is.True);
        Assert.That(await helper.TryStartAsync().ConfigureAwait(false), Is.True);

        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (player.Attributes[Stats.IsMuHelperActive] > 0 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(20).ConfigureAwait(false);
        }

        Assert.That(player.Attributes[Stats.IsMuHelperActive], Is.Zero);
        await Task.Delay(200).ConfigureAwait(false);
        await helper.StopAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        configuration.PayInterval = TimeSpan.FromMinutes(5);
        Assert.That(player.TryAddMoney(cost), Is.True);
        Assert.That(await helper.TryStartAsync().ConfigureAwait(false), Is.True);
        await helper.StopAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
    }
}
