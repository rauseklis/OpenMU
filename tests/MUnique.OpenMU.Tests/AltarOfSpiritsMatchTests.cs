// <copyright file="AltarOfSpiritsMatchTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

/// <summary>
/// Tests the scoring rules of the "Altar of Spirits" battleground.
/// </summary>
[TestFixture]
public class AltarOfSpiritsMatchTests
{
    private static readonly AltarOfSpiritsFormat TestFormat = new(1, 1000, 3);

    /// <summary>
    /// Tests that an owned altar gives 10 points every 3 seconds.
    /// </summary>
    [Test]
    public void AltarGivesPointsEveryThreeSeconds()
    {
        var match = new AltarOfSpiritsMatch(TestFormat);
        match.SetAltarOwner(0, BattlegroundTeam.Azure);

        match.Advance(TimeSpan.FromSeconds(2));
        Assert.That(match.GetScore(BattlegroundTeam.Azure), Is.EqualTo(0));

        match.Advance(TimeSpan.FromSeconds(3));
        Assert.That(match.GetScore(BattlegroundTeam.Azure), Is.EqualTo(10));

        match.Advance(TimeSpan.FromSeconds(9));
        Assert.That(match.GetScore(BattlegroundTeam.Azure), Is.EqualTo(30));
        Assert.That(match.GetScore(BattlegroundTeam.Violet), Is.EqualTo(0));
    }

    /// <summary>
    /// Tests that a neutral altar gives nothing and that every altar of a team counts.
    /// </summary>
    [Test]
    public void EveryOwnedAltarCounts()
    {
        var match = new AltarOfSpiritsMatch(TestFormat);
        match.SetAltarOwner(0, BattlegroundTeam.Azure);
        match.SetAltarOwner(1, BattlegroundTeam.Azure);
        match.SetAltarOwner(2, null);

        match.Advance(TimeSpan.FromSeconds(3));

        Assert.That(match.GetScore(BattlegroundTeam.Azure), Is.EqualTo(20));
        Assert.That(match.GetScore(BattlegroundTeam.Violet), Is.EqualTo(0));
    }

    /// <summary>
    /// Tests that a kill gives 20 points before and 30 points after the burning time.
    /// </summary>
    [Test]
    public void KillGivesMorePointsInBurningTime()
    {
        var match = new AltarOfSpiritsMatch(TestFormat);
        Assert.That(match.RegisterKill(BattlegroundTeam.Violet), Is.EqualTo(20));

        match.Advance(TimeSpan.FromSeconds(450));
        Assert.That(match.IsBurningTime, Is.True);
        Assert.That(match.RegisterKill(BattlegroundTeam.Violet), Is.EqualTo(30));
        Assert.That(match.GetScore(BattlegroundTeam.Violet), Is.EqualTo(50));
    }

    /// <summary>
    /// Tests that altars give 20 points per tick in the burning time.
    /// </summary>
    [Test]
    public void AltarGivesMorePointsInBurningTime()
    {
        var match = new AltarOfSpiritsMatch(new AltarOfSpiritsFormat(1, 100000, 1));
        match.Advance(TimeSpan.FromSeconds(450));
        match.SetAltarOwner(0, BattlegroundTeam.Azure);

        match.Advance(TimeSpan.FromSeconds(453));

        Assert.That(match.GetScore(BattlegroundTeam.Azure), Is.EqualTo(20));
    }

    /// <summary>
    /// Tests that each next boss kill gives more points, up to the maximum.
    /// </summary>
    [Test]
    public void BossKillsGiveMorePointsEachTime()
    {
        var match = new AltarOfSpiritsMatch(new AltarOfSpiritsFormat(1, 100000, 1));
        var points = Enumerable.Range(0, 6).Select(_ => match.RegisterBossKill(BattlegroundTeam.Azure)).ToList();

        Assert.That(points, Is.EqualTo(new[] { 50, 100, 150, 200, 250, 250 }));
    }

    /// <summary>
    /// Tests that the first team reaching the winning score wins at once.
    /// </summary>
    [Test]
    public void ReachingWinningScoreEndsTheMatch()
    {
        var match = new AltarOfSpiritsMatch(new AltarOfSpiritsFormat(1, 100, 1));
        for (var i = 0; i < 5; i++)
        {
            Assert.That(match.IsFinished, Is.False);
            match.RegisterKill(BattlegroundTeam.Violet);
        }

        Assert.That(match.IsFinished, Is.True);
        Assert.That(match.Winner, Is.EqualTo(BattlegroundTeam.Violet));
    }

    /// <summary>
    /// Tests that nothing counts anymore after the match is over.
    /// </summary>
    [Test]
    public void NothingCountsAfterTheEnd()
    {
        var match = new AltarOfSpiritsMatch(new AltarOfSpiritsFormat(1, 20, 1));
        match.RegisterKill(BattlegroundTeam.Azure);

        Assert.That(match.IsFinished, Is.True);
        Assert.That(match.RegisterKill(BattlegroundTeam.Violet), Is.EqualTo(0));
        Assert.That(match.RegisterBossKill(BattlegroundTeam.Violet), Is.EqualTo(0));
        Assert.That(match.GetScore(BattlegroundTeam.Violet), Is.EqualTo(0));
    }

    /// <summary>
    /// Tests that after 15 minutes the team with more points wins.
    /// </summary>
    [Test]
    public void TeamWithMorePointsWinsAfterFifteenMinutes()
    {
        var match = new AltarOfSpiritsMatch(TestFormat);
        match.RegisterKill(BattlegroundTeam.Azure);
        match.RegisterKill(BattlegroundTeam.Azure);
        match.RegisterKill(BattlegroundTeam.Violet);

        match.Advance(TimeSpan.FromMinutes(14));
        Assert.That(match.IsFinished, Is.False);

        match.Advance(TimeSpan.FromMinutes(16));
        Assert.That(match.IsFinished, Is.True);
        Assert.That(match.Elapsed, Is.EqualTo(AltarOfSpiritsMatch.MatchDuration));
        Assert.That(match.Winner, Is.EqualTo(BattlegroundTeam.Azure));
    }

    /// <summary>
    /// Tests that the same points after 15 minutes are a draw.
    /// </summary>
    [Test]
    public void EqualPointsAreADraw()
    {
        var match = new AltarOfSpiritsMatch(TestFormat);
        match.RegisterKill(BattlegroundTeam.Azure);
        match.RegisterKill(BattlegroundTeam.Violet);

        match.Advance(TimeSpan.FromMinutes(15));

        Assert.That(match.IsFinished, Is.True);
        Assert.That(match.Winner, Is.Null);
    }

    /// <summary>
    /// Tests that capturing an altar after the end of the match changes nothing.
    /// </summary>
    [Test]
    public void AltarCannotChangeAfterTheEnd()
    {
        var match = new AltarOfSpiritsMatch(TestFormat);
        match.Advance(TimeSpan.FromMinutes(15));

        match.SetAltarOwner(0, BattlegroundTeam.Azure);

        Assert.That(match.GetAltarOwner(0), Is.Null);
    }

    /// <summary>
    /// Tests that all formats have the expected team sizes.
    /// </summary>
    [Test]
    public void FormatsHaveTheExpectedTeamSizes()
    {
        Assert.That(AltarOfSpiritsFormat.OneVsOne.TeamSize, Is.EqualTo(1));
        Assert.That(AltarOfSpiritsFormat.FiveVsFive.TeamSize, Is.EqualTo(5));
        Assert.That(AltarOfSpiritsFormat.TenVsTen.TeamSize, Is.EqualTo(10));
        Assert.That(AltarOfSpiritsFormat.TwentyVsTwenty.TeamSize, Is.EqualTo(20));
    }
}
