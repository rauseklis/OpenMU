// <copyright file="TextExport.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Texts;

using MUnique.OpenMU.QuestContent.Generation;

/// <summary>
/// The texts of one quest with its identifiers, as the client export reads them.
/// </summary>
/// <param name="Id">The quest id.</param>
/// <param name="Group">The quest group.</param>
/// <param name="Number">The quest number; the start number is <c>Number - 1</c>, the refuse number <c>Number + 1</c>.</param>
/// <param name="Title">The title.</param>
/// <param name="Offer">The offer text.</param>
/// <param name="Task">The task text.</param>
/// <param name="Refuse">The refuse text.</param>
/// <param name="Summary">The quest log line.</param>
public record TextEntry(string Id, int Group, int Number, string Title, string Offer, string Task, string Refuse, string Summary);

/// <summary>
/// Builds the file which the client export reads.
/// </summary>
public static class TextExport
{
    private const int MaximumTitleLength = 30;

    /// <summary>
    /// Gives every quest the title of its texts.
    /// </summary>
    /// <param name="quests">The quests.</param>
    /// <param name="story">The story.</param>
    /// <param name="monsterNames">The names of the monsters by number.</param>
    /// <returns>The same quests with their final titles.</returns>
    public static IReadOnlyList<QuestSpec> WithTitles(IReadOnlyList<QuestSpec> quests, StoryFile story, IReadOnlyDictionary<short, string> monsterNames)
    {
        return quests.Zip(Build(quests, story, monsterNames), (q, e) => q with { Title = e.Title }).ToList();
    }

    /// <summary>
    /// Builds the text entries of a chapter.
    /// </summary>
    /// <param name="quests">The quests.</param>
    /// <param name="story">The story.</param>
    /// <param name="monsterNames">The names of the monsters by number.</param>
    /// <returns>One entry for each quest, in the order of the quests.</returns>
    public static IReadOnlyList<TextEntry> Build(IReadOnlyList<QuestSpec> quests, StoryFile story, IReadOnlyDictionary<short, string> monsterNames)
    {
        var used = new Dictionary<(string Map, int MinimumResets, string Title), int>();
        return quests
            .Select(q =>
            {
                var t = TextBuilder.For(q, story, monsterNames);
                var key = (q.Map, q.MinimumResets, t.Title);
                var repeat = used.GetValueOrDefault(key) + 1;
                used[key] = repeat;
                return new TextEntry(q.Id, q.Group, q.Number, Numbered(t.Title, repeat), t.Offer, t.Task, t.Refuse, t.Summary);
            })
            .ToList();
    }

    // A map with few monsters asks for them more than once, so later quests with the same title are numbered.
    private static string Numbered(string title, int repeat)
    {
        if (repeat == 1)
        {
            return title;
        }

        var suffix = " " + Roman(repeat);
        if (title.Length + suffix.Length > MaximumTitleLength)
        {
            title = title[..(MaximumTitleLength - suffix.Length)];
        }

        return title + suffix;
    }

    private static string Roman(int number)
    {
        var tens = new[] { string.Empty, "X", "XX", "XXX" };
        var ones = new[] { string.Empty, "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX" };
        return tens[number / 10] + ones[number % 10];
    }
}
