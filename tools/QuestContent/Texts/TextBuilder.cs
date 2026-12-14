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
/// Builds the texts of the quests from templates and the story.
/// </summary>
public static class TextBuilder
{
    private const int LineLength = 34;
    private const int BonusGroup = 101;

    /// <summary>
    /// Builds the texts of a quest.
    /// </summary>
    /// <param name="quest">The quest.</param>
    /// <param name="story">The story.</param>
    /// <param name="monsterNames">The names of the monsters by number.</param>
    /// <returns>The texts.</returns>
    public static QuestTexts For(QuestSpec quest, StoryFile story, IReadOnlyDictionary<short, string> monsterNames)
    {
        var slot = int.Parse(quest.Id[^2..], System.Globalization.CultureInfo.InvariantCulture) - 1;
        var block = int.Parse(quest.Id.AsSpan(1, 2), System.Globalization.CultureInfo.InvariantCulture);
        var kill = quest.Kills[0];
        var name = monsterNames[kill.Monster];
        var isBonus = quest.Group == BonusGroup;

        // The counts depend on the reset of the player, so no text names them; the quest window shows them.
        var title = isBonus ? $"Bonus: {name}" : name;
        var offer = slot is 0 or 9 && !isBonus
            ? Fill(story.Beats[((block * 2) + (slot / 9)) % story.Beats.Count].Offer, kill, name)
            : isBonus
                ? $"A bonus hunt. {name} rules {kill.MapName}; strike him down if you dare."
                : $"The land needs a hunter. Thin out the {name} in {kill.MapName} for a fair reward.";
        var task = $"Defeat {name} in {kill.MapName}, then return to Roland.";
        var summary = $"Return to Roland after defeating {name}.";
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
