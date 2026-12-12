// <copyright file="TextTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Tests;

using System.IO;
using MUnique.OpenMU.QuestContent.Generation;
using MUnique.OpenMU.QuestContent.Rules;
using MUnique.OpenMU.QuestContent.Texts;

/// <summary>
/// Tests the generated quest texts.
/// </summary>
[TestFixture]
public class TextTests
{
    /// <summary>
    /// Every quest has texts which fit the quest window.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task EveryQuestHasTextsWithinTheLineLimitsAsync()
    {
        foreach (var (quest, texts) in await BuildAsync().ConfigureAwait(false))
        {
            Assert.That(texts.Title.Length, Is.InRange(3, 30), quest.Id);
            AssertLines(quest.Id, "offer", texts.Offer, 4);
            AssertLines(quest.Id, "task", texts.Task, 3);
            AssertLines(quest.Id, "summary", texts.Summary, 3);
            AssertLines(quest.Id, "refuse", texts.Refuse, 3);
        }
    }

    /// <summary>
    /// The gold quest says that five different classes are needed.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task GoldQuestTextStatesTheFiveClassRequirementAsync()
    {
        var gold = (await BuildAsync().ConfigureAwait(false)).Single(p => p.Quest.Chain == "gold").Texts;

        var all = (gold.Offer + gold.Task).Replace(";", " ");
        Assert.That(all, Does.Contain("five different classes"));
    }

    /// <summary>
    /// No two quests of a chapter share a title.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TitlesAreUniqueInAChapterAsync()
    {
        var titles = (await BuildAsync().ConfigureAwait(false)).Select(p => p.Texts.Title).ToList();

        Assert.That(titles.Distinct().Count(), Is.EqualTo(titles.Count));
    }

    /// <summary>
    /// The story texts mention the monster which the quest really asks for.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StoryTextsNameTheRealMonsterAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var built = await BuildAsync().ConfigureAwait(false);

        var (quest, texts) = built.First(p => p.Quest.Chain == "story");
        var kill = quest.Kills[0];
        var name = catalog.Monsters.Single(m => m.Number == kill.Monster).Name;
        Assert.That((texts.Offer + texts.Task).Replace(";", " "), Does.Contain(name));
    }

    /// <summary>
    /// Both servers share the client's quest files, so the texts must not depend on the kill counts.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TextsAreTheSameForBothServersAsync()
    {
        var x5 = (await BuildAsync(ServerProfile.X5).ConfigureAwait(false)).Select(p => p.Texts).ToList();
        var x500 = (await BuildAsync(ServerProfile.X500).ConfigureAwait(false)).Select(p => p.Texts).ToList();

        Assert.That(x500, Is.EqualTo(x5));
    }

    /// <summary>
    /// The text export has one entry for each quest, in the order of the chapter.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TextExportCoversEveryQuestAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = ChapterGenerator.Generate(1, ServerProfile.X5, catalog, ChapterRules.Default);
        var story = StoryFile.Load(Path.Combine(AppContext.BaseDirectory, "content", "story", "chapter-001.json"));
        var names = catalog.Monsters.ToDictionary(m => m.Number, m => m.Name);

        var entries = TextExport.Build(quests, story, names);

        Assert.That(entries.Select(e => e.Id), Is.EqualTo(quests.Select(q => q.Id)));
        Assert.That(entries.All(e => e.Title.Length > 0 && e.Offer.Length > 0 && e.Task.Length > 0), Is.True);
        Assert.That(entries.Select(e => (e.Group, e.Number)), Is.EqualTo(quests.Select(q => (q.Group, q.Number))));
    }

    /// <summary>
    /// The quests get the titles of their texts, so that chat messages and the quest log use the same names.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task QuestsGetTheTitlesOfTheirTextsAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = ChapterGenerator.Generate(1, ServerProfile.X5, catalog, ChapterRules.Default);
        var story = StoryFile.Load(Path.Combine(AppContext.BaseDirectory, "content", "story", "chapter-001.json"));
        var names = catalog.Monsters.ToDictionary(m => m.Number, m => m.Name);

        var titled = TextExport.WithTitles(quests, story, names);

        Assert.That(titled[0].Title, Is.EqualTo("The First Omen"));
        Assert.That(titled.Select(q => q.Id), Is.EqualTo(quests.Select(q => q.Id)));
        Assert.That(titled.Select(q => q.Rewards), Is.EqualTo(quests.Select(q => q.Rewards)));
    }

    private static void AssertLines(string id, string what, string text, int maxLines)
    {
        var lines = text.Split(';');
        Assert.That(lines.Length, Is.LessThanOrEqualTo(maxLines), $"{id} {what}: {text}");
        Assert.That(lines.Select(l => l.Length), Has.All.LessThanOrEqualTo(34), $"{id} {what}: {text}");
    }

    private static async Task<List<(QuestSpec Quest, QuestTexts Texts)>> BuildAsync(ServerProfile server = ServerProfile.X5)
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = ChapterGenerator.Generate(1, server, catalog, ChapterRules.Default);
        var story = StoryFile.Load(Path.Combine(AppContext.BaseDirectory, "content", "story", "chapter-001.json"));
        var names = catalog.Monsters.ToDictionary(m => m.Number, m => m.Name);
        var entries = TextExport.Build(quests, story, names);
        return quests.Zip(entries, (q, e) => (q, new QuestTexts(e.Title, e.Offer, e.Task, e.Refuse, e.Summary))).ToList();
    }
}
