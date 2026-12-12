// <copyright file="TextBuilder.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Texts;

using System.Text;
using MUnique.OpenMU.QuestContent.Generation;

/// <summary>
/// The texts of one quest. Lines are separated by <c>;</c>, as the client expects it.
/// </summary>
/// <param name="Title">The title.</param>
/// <param name="Offer">What Roland says when he offers the quest.</param>
/// <param name="Task">What the player has to do.</param>
/// <param name="Refuse">What Roland says when the quest is refused.</param>
/// <param name="Summary">The line of the quest log.</param>
public record QuestTexts(string Title, string Offer, string Task, string Refuse, string Summary);

/// <summary>
/// Builds the texts of the quests from templates and the story of the chapter.
/// </summary>
public static class TextBuilder
{
    private const int LineLength = 34;

    /// <summary>
    /// Builds the texts of a quest.
    /// </summary>
    /// <param name="quest">The quest.</param>
    /// <param name="story">The story of the chapter.</param>
    /// <param name="monsterNames">The names of the monsters by number.</param>
    /// <returns>The texts.</returns>
    public static QuestTexts For(QuestSpec quest, StoryFile story, IReadOnlyDictionary<short, string> monsterNames)
    {
        var step = int.Parse(quest.Id[^2..], System.Globalization.CultureInfo.InvariantCulture) - 1;
        var first = quest.Kills[0];
        var firstName = monsterNames[first.Monster];
        var kills = string.Join(" and ", quest.Kills.Select(k => $"{k.Count}x {monsterNames[k.Monster]}"));
        var places = string.Join(" / ", quest.Kills.Select(k => k.MapName).Distinct());

        string title;
        string offer;
        string task;
        switch (quest.Chain)
        {
            case "story":
                var beat = story.Beats[step];
                title = beat.Title;
                offer = Fill(beat.Offer, first, firstName);
                task = $"Defeat {kills} in {places}, then return to Roland.";
                break;
            case "hunting":
                title = $"Hunt: {firstName}";
                offer = $"The land needs a hunter. Thin out {first.Count}x {firstName} in {first.MapName} for a fair reward.";
                task = $"Defeat {kills} in {places}, then return to Roland.";
                break;
            case "collection":
                title = $"Slay: {firstName}";
                offer = $"I need proof of strength. Hunt in {places} and bring me word of your triumph.";
                task = $"Defeat {kills}, then return to Roland.";
                break;
            case "challenge":
                title = $"Trial: {firstName}";
                offer = $"A true trial awaits. Only the bold take on {first.Count}x {firstName} in {first.MapName}.";
                task = $"Defeat {kills} in {places}, then return to Roland.";
                break;
            default:
                title = $"Gold Party: {firstName}";
                offer = $"Five heroes of five different classes must stand as one. Defeat {kills} in {places} together.";
                task = $"Bring a party of five different classes. Defeat {kills} in {places}.";
                break;
        }

        var summary = $"Return to Roland after defeating {kills}.";
        return new QuestTexts(
            title,
            Wrap(offer),
            Wrap(task),
            Wrap("Come back when you are ready. (The quest has been cancelled.)"),
            Wrap(summary));
    }

    private static string Fill(string template, KillSpec kill, string monsterName)
    {
        return template
            .Replace("{count}", kill.Count.ToString(), StringComparison.Ordinal)
            .Replace("{monster}", monsterName, StringComparison.Ordinal)
            .Replace("{map}", kill.MapName, StringComparison.Ordinal);
    }

    private static string Wrap(string text)
    {
        var lines = new List<string>();
        var line = new StringBuilder();
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0 && line.Length + 1 + word.Length > LineLength)
            {
                lines.Add(line.ToString());
                line.Clear();
            }

            if (line.Length > 0)
            {
                line.Append(' ');
            }

            line.Append(word);
        }

        if (line.Length > 0)
        {
            lines.Add(line.ToString());
        }

        return string.Join(';', lines);
    }
}
