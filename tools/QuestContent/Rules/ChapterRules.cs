// <copyright file="ChapterRules.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Rules;

using System.IO;
using System.Text.Json;

/// <summary>
/// The server this content is generated for. Only the kill counts differ.
/// </summary>
public enum ServerProfile
{
    /// <summary>
    /// The server with five times the experience.
    /// </summary>
    X5,

    /// <summary>
    /// The server with five hundred times the experience.
    /// </summary>
    X500,
}

/// <summary>
/// The tunable numbers of the content generation, loaded from <c>content/rules.json</c>.
/// </summary>
/// <param name="KillsPerMinute">How many monsters of a fitting level a character kills per minute on the x5 server.</param>
/// <param name="X500Factor">The factor which turns x5 kill counts into x500 kill counts.</param>
/// <param name="MinimumKills">The smallest kill count of a requirement.</param>
/// <param name="MaxStatPointQuests">The most quests of a chapter which may reward stat points.</param>
/// <param name="MaxStatPointsPerChapter">The most stat points a chapter may reward in total.</param>
public record ChapterRules(double KillsPerMinute, double X500Factor, int MinimumKills, int MaxStatPointQuests, int MaxStatPointsPerChapter)
{
    /// <summary>
    /// Gets the default rules.
    /// </summary>
    public static ChapterRules Default { get; } = new(6.0, 0.5, 5, 12, 800);

    /// <summary>
    /// Loads the rules from a JSON file.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>The rules.</returns>
    public static ChapterRules Load(string path)
    {
        return JsonSerializer.Deserialize<ChapterRules>(File.ReadAllText(path)) ?? throw new InvalidDataException($"{path} is empty.");
    }
}
