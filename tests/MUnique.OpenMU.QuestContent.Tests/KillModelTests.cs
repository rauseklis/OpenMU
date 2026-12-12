// <copyright file="KillModelTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Tests;

using System.IO;
using MUnique.OpenMU.QuestContent.Rules;

/// <summary>
/// Tests how the base kill count of a quest becomes the count of a chapter and a server.
/// </summary>
[TestFixture]
public class KillModelTests
{
    /// <summary>
    /// Chapter one on the x500 server asks for exactly the base count, the x5 server for twice as much.
    /// </summary>
    [Test]
    public void ChapterOneUsesTheBaseCounts()
    {
        Assert.That(KillModel.Kills(75, 1, ServerProfile.X500, ChapterRules.Default), Is.EqualTo(75));
        Assert.That(KillModel.Kills(75, 1, ServerProfile.X5, ChapterRules.Default), Is.EqualTo(150));
    }

    /// <summary>
    /// Later chapters ask for more, up to five times as much in chapter fifty.
    /// </summary>
    [Test]
    public void ChapterFiftyAsksForFiveTimesAsMuch()
    {
        var counts = Enumerable.Range(1, 50).Select(chapter => KillModel.Kills(100, chapter, ServerProfile.X500, ChapterRules.Default)).ToList();

        Assert.That(counts, Is.Ordered);
        Assert.That(counts[^1], Is.EqualTo(500));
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
