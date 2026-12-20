// <copyright file="AltarOfSpiritsFormat.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

/// <summary>
/// The settings of one match format of the "Altar of Spirits" battleground.
/// </summary>
/// <param name="TeamSize">The number of players per team (1 for tests, 5, 10 or 20).</param>
/// <param name="WinningScore">The score which wins the match at once.</param>
/// <param name="AltarCount">The number of altars in the arena.</param>
public sealed record AltarOfSpiritsFormat(int TeamSize, int WinningScore, int AltarCount)
{
    /// <summary>
    /// Gets the test format: one player per team, to try the whole logic on the small arena.
    /// </summary>
    /// <remarks>The score and altar count are our own test values, not from the original game.</remarks>
    public static AltarOfSpiritsFormat OneVsOne { get; } = new(1, 1200, 2);

    /// <summary>
    /// Gets the 5 vs 5 format.
    /// </summary>
    /// <remarks>The original game has a winning score per format, but its numbers are unknown. These are placeholders.</remarks>
    public static AltarOfSpiritsFormat FiveVsFive { get; } = new(5, 2000, 2);

    /// <summary>
    /// Gets the 10 vs 10 format. The score is a placeholder, see <see cref="FiveVsFive"/>.
    /// </summary>
    public static AltarOfSpiritsFormat TenVsTen { get; } = new(10, 3000, 4);

    /// <summary>
    /// Gets the 20 vs 20 format. The score is a placeholder, see <see cref="FiveVsFive"/>.
    /// </summary>
    public static AltarOfSpiritsFormat TwentyVsTwenty { get; } = new(20, 4000, 6);
}
