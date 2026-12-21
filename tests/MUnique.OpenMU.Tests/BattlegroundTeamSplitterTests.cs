// <copyright file="BattlegroundTeamSplitterTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

/// <summary>
/// Tests the fair split into teams of the battleground.
/// </summary>
[TestFixture]
public class BattlegroundTeamSplitterTests
{
    /// <summary>
    /// With 21 players the teams are 11 and 10, and their strength is close.
    /// </summary>
    [Test]
    public void TwentyOnePlayersAreSplitFairly()
    {
        var strengths = Enumerable.Range(1, 21).Select(i => (long)i * 37 % 200 + (i > 15 ? 20000 : 0)).ToList();
        var (first, second) = BattlegroundTeamSplitter.Split(strengths, s => s, new Random(1));

        Assert.That(Math.Abs(first.Count - second.Count), Is.EqualTo(1));
        Assert.That(first.Count + second.Count, Is.EqualTo(21));
        var difference = Math.Abs(first.Sum() - second.Sum());
        Assert.That(difference, Is.LessThan(strengths.Max()), "The strength sums differ by more than the strongest player.");
    }

    /// <summary>
    /// An even number of players gives teams of the same size, and everybody is in one team.
    /// </summary>
    [Test]
    public void EvenNumberGivesSameSizesAndNobodyIsLost()
    {
        var players = Enumerable.Range(1, 20).ToList();
        var (first, second) = BattlegroundTeamSplitter.Split(players, p => p, new Random(7));

        Assert.That(first.Count, Is.EqualTo(10));
        Assert.That(second.Count, Is.EqualTo(10));
        Assert.That(first.Concat(second).OrderBy(p => p), Is.EqualTo(players));
    }

    /// <summary>
    /// The two strongest players are never in the same team.
    /// </summary>
    [Test]
    public void TheTwoStrongestAreSeparated()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var (first, second) = BattlegroundTeamSplitter.Split(Enumerable.Range(1, 9), p => p, new Random(seed));
            Assert.That(first.Contains(9) && first.Contains(8) || second.Contains(9) && second.Contains(8), Is.False);
        }
    }
}
