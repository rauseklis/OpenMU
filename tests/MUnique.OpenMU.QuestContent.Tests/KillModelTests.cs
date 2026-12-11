// <copyright file="KillModelTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Tests;

using System.IO;
using MUnique.OpenMU.QuestContent.Rules;

/// <summary>
/// Tests how the target time of a quest becomes a number of kills.
/// </summary>
[TestFixture]
public class KillModelTests
{
    /// <summary>
    /// The first quest of chapter one takes about ten minutes at the start, rising inside the chapter.
    /// </summary>
    [Test]
    public void ChapterOneStartsAroundTenMinutes()
    {
        Assert.That(KillModel.TargetMinutes(1, 0, 50), Is.InRange(5.0, 8.0));
        Assert.That(KillModel.TargetMinutes(1, 49, 50), Is.InRange(14.0, 15.0));
    }

    /// <summary>
    /// The quests of chapter fifty take about fifty minutes on average.
    /// </summary>
    [Test]
    public void ChapterFiftyIsAroundFiftyMinutes()
    {
        var average = Enumerable.Range(0, 50).Average(step => KillModel.TargetMinutes(50, step, 50));

        Assert.That(average, Is.InRange(45.0, 55.0));
    }

    /// <summary>
    /// Inside a chapter, a later quest never takes less time than an earlier one.
    /// </summary>
    [Test]
    public void TargetMinutesNeverDecreaseWithinAChapter()
    {
        for (var chapter = 1; chapter <= 50; chapter += 7)
        {
            var minutes = Enumerable.Range(0, 50).Select(step => KillModel.TargetMinutes(chapter, step, 50)).ToList();
            Assert.That(minutes, Is.Ordered, $"chapter {chapter}");
        }
    }

    /// <summary>
    /// The fast server needs fewer kills, but never fewer than five.
    /// </summary>
    [Test]
    public void X500NeedsFewerKillsButNotZero()
    {
        var rules = ChapterRules.Default;

        var x5 = KillModel.Kills(10, 6, ServerProfile.X5, rules);
        var x500 = KillModel.Kills(10, 6, ServerProfile.X500, rules);

        Assert.That(x500, Is.LessThan(x5));
        Assert.That(x500, Is.GreaterThanOrEqualTo(5));
        Assert.That(KillModel.Kills(0.1, 1, ServerProfile.X500, rules), Is.EqualTo(5));
    }

    /// <summary>
    /// The rules file shipped with the tool holds the same values as the defaults.
    /// </summary>
    [Test]
    public void RulesFileMatchesTheDefaults()
    {
        var fromFile = ChapterRules.Load(Path.Combine(AppContext.BaseDirectory, "content", "rules.json"));

        Assert.That(fromFile, Is.EqualTo(ChapterRules.Default));
    }
}
