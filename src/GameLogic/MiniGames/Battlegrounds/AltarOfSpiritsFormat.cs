// <copyright file="AltarOfSpiritsFormat.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

/// <summary>
/// The settings of one match format of the "Altar of Spirits" battleground.
/// </summary>
/// <param name="TeamSize">The maximum number of players per team.</param>
/// <param name="WinningScore">The score which wins the match at once.</param>
/// <param name="AltarCount">The number of altars in the arena.</param>
public sealed record AltarOfSpiritsFormat(int TeamSize, int WinningScore, int AltarCount)
{
    /// <summary>
    /// Gets the number of free starting places on one side of the arena (see <see cref="BattlegroundContext"/>).
    /// It is at least the team size, so that everyone gets an own place.
    /// </summary>
    public const int PlacesPerSide = 24;

    /// <summary>
    /// Gets the maximum number of players per team.
    /// </summary>
    public const int MaxTeamSize = 20;

    /// <summary>
    /// Gets the format of the event: up to 20 players per team.
    /// </summary>
    /// <remarks>The winning score is our own placeholder, not from the original game.</remarks>
    public static AltarOfSpiritsFormat Standard { get; } = new(MaxTeamSize, 3000, 3);
}
