// <copyright file="ClientTextLimit.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView;

/// <summary>
/// Shortens texts of other players to what the game client has room for.
/// </summary>
/// <remarks>
/// The client has a fixed amount of room for each of these texts.
/// </remarks>
public static class ClientTextLimit
{
    /// <summary>
    /// The maximum size of a chat or whisper message in bytes, without the terminating zero.
    /// </summary>
    public const int ChatMessage = 89;

    /// <summary>
    /// The maximum size of the text of a letter in bytes, without the terminating zero.
    /// </summary>
    public const int LetterText = 999;

    /// <summary>
    /// Shortens the text, if its UTF-8 representation is longer than the limit. Characters are not split.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="maximumBytes">The maximum number of bytes.</param>
    /// <returns>The text, which fits into the given number of bytes.</returns>
    public static string Apply(string text, int maximumBytes)
    {
        var bytes = 0;
        var length = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            bytes += rune.Utf8SequenceLength;
            if (bytes > maximumBytes)
            {
                return text[..length];
            }

            length += rune.Utf16SequenceLength;
        }

        return text;
    }
}
