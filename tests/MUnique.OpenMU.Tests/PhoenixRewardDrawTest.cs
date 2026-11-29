// <copyright file="PhoenixRewardDrawTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// Tests the <see cref="PhoenixRewardDraw"/>.
/// </summary>
[TestFixture]
public class PhoenixRewardDrawTest
{
    private const long MaxHealth = 1_000_000;

    private const double Share = 0.25;

    /// <summary>
    /// Nobody reached the minimum damage, so nobody gets a feather.
    /// </summary>
    [Test]
    public void NobodyQualifies_ReturnsEmpty()
    {
        var damage = new Dictionary<string, long> { ["a"] = 249_999, ["b"] = 1 };

        Assert.That(PhoenixRewardDraw.SelectWinners(damage, MaxHealth, Share, 3, _ => 0), Is.Empty);
    }

    /// <summary>
    /// One qualifier gets exactly one feather.
    /// </summary>
    [Test]
    public void OneQualifier_GetsOnlyOneFeather()
    {
        var damage = new Dictionary<string, long> { ["a"] = 300_000, ["b"] = 100 };

        Assert.That(PhoenixRewardDraw.SelectWinners(damage, MaxHealth, Share, 3, _ => 0), Is.EqualTo(new[] { "a" }));
    }

    /// <summary>
    /// The top damage dealer always gets the first feather.
    /// </summary>
    [Test]
    public void TopDamageAlwaysWinsFirst()
    {
        var damage = new Dictionary<string, long> { ["low"] = 260_000, ["top"] = 400_000, ["mid"] = 300_000 };

        var winners = PhoenixRewardDraw.SelectWinners(damage, MaxHealth, Share, 3, n => n - 1);

        Assert.That(winners[0], Is.EqualTo("top"));
    }

    /// <summary>
    /// Nobody wins twice and there are never more winners than feathers.
    /// </summary>
    [Test]
    public void NoDuplicates_AndAtMostFeatherCount()
    {
        var damage = new Dictionary<string, long> { ["a"] = 250_000, ["b"] = 250_000, ["c"] = 250_000, ["d"] = 250_000 };

        var winners = PhoenixRewardDraw.SelectWinners(damage, MaxHealth, Share, 3, _ => 0);

        Assert.That(winners, Has.Count.EqualTo(3));
        Assert.That(winners.Distinct().Count(), Is.EqualTo(3));
    }

    /// <summary>
    /// The lottery for the remaining feathers is weighted by the dealt damage.
    /// </summary>
    [Test]
    public void LotteryIsWeightedByDamage()
    {
        var damage = new Dictionary<string, long> { ["top"] = 400_000, ["big"] = 300_000, ["small"] = 250_000 };

        // After "top", the remaining weights are big=300_000 and small=250_000 (ordered by damage).
        var pickBig = PhoenixRewardDraw.SelectWinners(damage, MaxHealth, Share, 2, _ => 0);
        var pickSmall = PhoenixRewardDraw.SelectWinners(damage, MaxHealth, Share, 2, n => n - 1);

        Assert.That(pickBig, Is.EqualTo(new[] { "top", "big" }));
        Assert.That(pickSmall, Is.EqualTo(new[] { "top", "small" }));
    }

    /// <summary>
    /// Exactly the minimum share qualifies.
    /// </summary>
    [Test]
    public void ThresholdIsInclusive()
    {
        var damage = new Dictionary<string, long> { ["a"] = 250_000 };

        Assert.That(PhoenixRewardDraw.SelectWinners(damage, MaxHealth, Share, 3, _ => 0), Is.EqualTo(new[] { "a" }));
    }

    /// <summary>
    /// Without feathers there are no winners.
    /// </summary>
    [Test]
    public void NonPositiveFeatherCount_ReturnsEmpty()
    {
        var damage = new Dictionary<string, long> { ["a"] = 900_000 };

        Assert.That(PhoenixRewardDraw.SelectWinners(damage, MaxHealth, Share, 0, _ => 0), Is.Empty);
    }
}
