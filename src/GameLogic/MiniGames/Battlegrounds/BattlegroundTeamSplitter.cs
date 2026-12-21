// <copyright file="BattlegroundTeamSplitter.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

/// <summary>
/// Splits the participants of the battleground into two teams of about the same strength.
/// </summary>
public static class BattlegroundTeamSplitter
{
    /// <summary>
    /// Splits the items into two groups: the strongest first, then alternating in the pattern A B B A A B B A ...,
    /// so that the sums of the strength are close to each other and the sizes differ by one at most.
    /// Items with the same strength are put in a random order, and which group becomes which team is random as well.
    /// </summary>
    /// <typeparam name="T">The type of the items, e.g. players.</typeparam>
    /// <param name="items">The items.</param>
    /// <param name="strength">The strength of an item.</param>
    /// <param name="random">The random number generator, to be able to test it.</param>
    /// <returns>The two groups.</returns>
    public static (List<T> First, List<T> Second) Split<T>(IEnumerable<T> items, Func<T, long> strength, Random random)
    {
        var ordered = items
            .OrderBy(_ => random.Next())
            .OrderByDescending(strength)
            .ToList();

        var first = new List<T>();
        var second = new List<T>();
        for (var i = 0; i < ordered.Count; i++)
        {
            var toFirst = i % 4 is 0 or 3;
            (toFirst ? first : second).Add(ordered[i]);
        }

        // The first group got the strongest player and, with an odd count, one more player,
        // so who gets which side is a coin flip.
        return random.Next(2) == 0 ? (first, second) : (second, first);
    }
}
