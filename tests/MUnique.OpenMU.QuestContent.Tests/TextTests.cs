// <copyright file="TextTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Tests;

using System.IO;
using MUnique.OpenMU.QuestContent.Generation;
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
    /// No two quests of one block share a title.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TitlesAreUniqueInABlockAsync()
    {
        foreach (var block in (await BuildAsync().ConfigureAwait(false)).GroupBy(p => p.Quest.Id[..3]))
        {
            Assert.That(block.Select(p => p.Texts.Title).Distinct().Count(), Is.EqualTo(10), block.Key);
        }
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

        var (quest, texts) = built.First(p => p.Quest.Id.EndsWith("-10", StringComparison.Ordinal));
        var kill = quest.Kills[0];
        var name = catalog.Monsters.Single(m => m.Number == kill.Monster).Name;
        Assert.That((texts.Offer + texts.Task).Replace(";", " "), Does.Contain(name));
    }

    /// <summary>
    /// The text export has one entry for each quest, in the order of the chapter.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TextExportCoversEveryQuestAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = QuestSetGenerator.Generate(catalog);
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
        var quests = QuestSetGenerator.Generate(catalog);
        var story = StoryFile.Load(Path.Combine(AppContext.BaseDirectory, "content", "story", "chapter-001.json"));
        var names = catalog.Monsters.ToDictionary(m => m.Number, m => m.Name);

        var titled = TextExport.WithTitles(quests, story, names);

        Assert.That(titled[0].Title, Is.EqualTo("Worm"));
        Assert.That(titled.Select(q => q.Id), Is.EqualTo(quests.Select(q => q.Id)));
        Assert.That(titled.Select(q => q.Rewards), Is.EqualTo(quests.Select(q => q.Rewards)));
    }

    private static void AssertLines(string id, string what, string text, int maxLines)
    {
        var lines = text.Split(';');
        Assert.That(lines.Length, Is.LessThanOrEqualTo(maxLines), $"{id} {what}: {text}");
        Assert.That(lines.Select(l => l.Length), Has.All.LessThanOrEqualTo(34), $"{id} {what}: {text}");
    }

    private static async Task<List<(QuestSpec Quest, QuestTexts Texts)>> BuildAsync()
    {
        var catalog = await TestData.GetCatalogAsync().ConfigureAwait(false);
        var quests = QuestSetGenerator.Generate(catalog);
        var story = StoryFile.Load(Path.Combine(AppContext.BaseDirectory, "content", "story", "chapter-001.json"));
        var names = catalog.Monsters.ToDictionary(m => m.Number, m => m.Name);
        var entries = TextExport.Build(quests, story, names);
        return quests.Zip(entries, (q, e) => (q, new QuestTexts(e.Title, e.Offer, e.Task, e.Refuse, e.Summary))).ToList();
    }
}
