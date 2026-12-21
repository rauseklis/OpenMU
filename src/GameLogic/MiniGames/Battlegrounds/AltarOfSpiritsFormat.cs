// <copyright file="AltarOfSpiritsFormat.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

/// <summary>
/// The settings of one match format of the "Altar of Spirits" battleground.
/// </summary>
/// <param name="TeamSize">The maximum number of players per team (the free starting places of one side).</param>
/// <param name="WinningScore">The score which wins the match at once.</param>
/// <param name="AltarCount">The number of altars in the arena.</param>
public sealed record AltarOfSpiritsFormat(int TeamSize, int WinningScore, int AltarCount)
{
    /// <summary>
    /// Gets the number of free places on one side of the arena (see <see cref="BattlegroundContext"/>).
    /// </summary>
    public const int PlacesPerSide = 39;

    /// <summary>
    /// Gets the format of the event: as many players per team as there are free places on one side.
    /// </summary>
    /// <remarks>The winning score is our own placeholder, not from the original game.</remarks>
    public static AltarOfSpiritsFormat Standard { get; } = new(PlacesPerSide, 2000, 3);
}
