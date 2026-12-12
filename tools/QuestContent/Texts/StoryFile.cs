// <copyright file="StoryFile.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Texts;

using System.IO;
using System.Text.Json;

/// <summary>
/// One beat of the story, told by Roland in one story quest.
/// </summary>
/// <param name="Title">The quest title.</param>
/// <param name="Offer">The text with the placeholders {count}, {monster} and {map}.</param>
public record StoryBeat(string Title, string Offer);

/// <summary>
/// The story of one chapter.
/// </summary>
/// <param name="ChapterTitle">The title of the chapter.</param>
/// <param name="Beats">The beats, one for each story quest in order.</param>
public record StoryFile(string ChapterTitle, IReadOnlyList<StoryBeat> Beats)
{
    /// <summary>
    /// Loads a story file.
    /// </summary>
    /// <param name="path">The path of the JSON file.</param>
    /// <returns>The story.</returns>
    public static StoryFile Load(string path)
    {
        return JsonSerializer.Deserialize<StoryFile>(File.ReadAllText(path)) ?? throw new InvalidDataException($"{path} is empty.");
    }
}
