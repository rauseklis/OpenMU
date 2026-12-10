// <copyright file="InstantMoveBudgetTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.GameLogic.AntiCheat;

/// <summary>
/// Tests the <see cref="InstantMoveBudget"/>.
/// </summary>
[TestFixture]
public class InstantMoveBudgetTests
{
    private static readonly DateTime Start = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Moves within the budget are allowed, the ones beyond it are refused until the window is over.
    /// </summary>
    [Test]
    public void MovesBeyondTheBudgetAreRefusedInEnforceMode()
    {
        var configuration = CreateConfiguration(AntiCheatMode.Enforce);
        var owner = new object();

        Assert.That(Move(configuration, owner, 15, Start), Is.False);
        Assert.That(Move(configuration, owner, 15, Start.AddSeconds(0.5)), Is.False);
        Assert.That(Move(configuration, owner, 15, Start.AddSeconds(1)), Is.True);
        Assert.That(Move(configuration, owner, 10, Start.AddSeconds(1.5)), Is.False);
        Assert.That(Move(configuration, owner, 15, Start.AddSeconds(3)), Is.False);
    }

    /// <summary>
    /// In shadow mode nothing is refused.
    /// </summary>
    [Test]
    public void NothingIsRefusedInShadowMode()
    {
        var configuration = CreateConfiguration(AntiCheatMode.Shadow);
        var owner = new object();

        for (var i = 0; i < 10; i++)
        {
            Assert.That(Move(configuration, owner, 15, Start), Is.False);
        }
    }

    /// <summary>
    /// Every player has its own budget.
    /// </summary>
    [Test]
    public void PlayersDoNotShareABudget()
    {
        var configuration = CreateConfiguration(AntiCheatMode.Enforce);
        var first = new object();

        Assert.That(Move(configuration, first, 40, Start), Is.False);
        Assert.That(Move(configuration, first, 1, Start), Is.True);
        Assert.That(Move(configuration, new object(), 40, Start), Is.False);
    }

    private static AntiCheatConfiguration CreateConfiguration(AntiCheatMode mode)
        => new() { InstantMoveMode = mode, InstantMoveMaximumTilesPerWindow = 40, InstantMoveWindowSeconds = 3 };

    private static bool Move(AntiCheatConfiguration configuration, object owner, double distance, DateTime time)
        => InstantMoveBudget.ShouldRefuse(configuration, NullLogger.Instance, owner, "account", distance, time);
}
