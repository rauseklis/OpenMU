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

    private const double Participation = 0.05;

    /// <summary>
    /// Nobody reached the minimum damage, so nobody gets a feather and nothing falls on the ground.
    /// </summary>
    [Test]
    public void NobodyQualifies_GivesNothing()
    {
        var damage = new Dictionary<string, long> { ["a"] = 249_999, ["b"] = 1 };

        var reward = PhoenixRewardDraw.Decide(damage, MaxHealth, Share, Participation, 3);

        Assert.That(reward.Winner, Is.Null);
        Assert.That(reward.GroundFeathers, Is.Zero);
    }

    /// <summary>
    /// A player who fought alone gets exactly one feather, and nothing is dropped.
    /// </summary>
    [Test]
    public void OnePlayerAlone_GetsOneFeather_NothingOnTheGround()
    {
        var damage = new Dictionary<string, long> { ["a"] = 1_000_000 };

        var reward = PhoenixRewardDraw.Decide(damage, MaxHealth, Share, Participation, 3);

        Assert.That(reward.Winner, Is.EqualTo("a"));
        Assert.That(reward.GroundFeathers, Is.Zero);
    }

    /// <summary>
    /// The top damage dealer is the winner, and one feather falls for each other participant, at most two.
    /// </summary>
    [Test]
    public void TopDamageWins_AndEachOtherParticipantAddsAGroundFeather()
    {
        var damage = new Dictionary<string, long> { ["low"] = 60_000, ["top"] = 400_000, ["mid"] = 300_000, ["tiny"] = 49_999 };

        var reward = PhoenixRewardDraw.Decide(damage, MaxHealth, Share, Participation, 3);

        Assert.That(reward.Winner, Is.EqualTo("top"));
        Assert.That(reward.GroundFeathers, Is.EqualTo(2), "mid and low took part, tiny did not.");

        damage.Remove("low");
        Assert.That(PhoenixRewardDraw.Decide(damage, MaxHealth, Share, Participation, 3).GroundFeathers, Is.EqualTo(1));
    }

    /// <summary>
    /// There are never more feathers than the feather count.
    /// </summary>
    [Test]
    public void GroundFeathers_AreCappedByTheFeatherCount()
    {
        var damage = new Dictionary<string, long> { ["a"] = 400_000, ["b"] = 200_000, ["c"] = 200_000, ["d"] = 200_000, ["e"] = 200_000 };

        Assert.That(PhoenixRewardDraw.Decide(damage, MaxHealth, Share, Participation, 3).GroundFeathers, Is.EqualTo(2));
        Assert.That(PhoenixRewardDraw.Decide(damage, MaxHealth, Share, Participation, 1).GroundFeathers, Is.Zero);
    }

    /// <summary>
    /// The thresholds are inclusive.
    /// </summary>
    [Test]
    public void Thresholds_AreInclusive()
    {
        var damage = new Dictionary<string, long> { ["a"] = 250_000, ["b"] = 50_000 };

        var reward = PhoenixRewardDraw.Decide(damage, MaxHealth, Share, Participation, 3);

        Assert.That(reward.Winner, Is.EqualTo("a"));
        Assert.That(reward.GroundFeathers, Is.EqualTo(1));
    }

    /// <summary>
    /// Without feathers there is no reward.
    /// </summary>
    [Test]
    public void NonPositiveFeatherCount_GivesNothing()
    {
        var damage = new Dictionary<string, long> { ["a"] = 900_000 };

        Assert.That(PhoenixRewardDraw.Decide(damage, MaxHealth, Share, Participation, 0).Winner, Is.Null);
    }
}
