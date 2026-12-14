// <copyright file="BaseClassExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// Extensions to find the base class of a character class, so that a class and its evolutions count as one.
/// </summary>
public static class BaseClassExtensions
{
    /// <summary>
    /// Gets the first generation class of the given class, by following the evolutions backwards.
    /// </summary>
    /// <param name="characterClass">The character class.</param>
    /// <param name="allClasses">All character classes of the game configuration.</param>
    /// <returns>The base class; the class itself if it is a first generation class.</returns>
    public static CharacterClass BaseClassOf(this CharacterClass characterClass, IEnumerable<CharacterClass> allClasses)
    {
        var all = allClasses.ToList();
        var current = characterClass;
        for (var guard = 0; guard < all.Count; guard++)
        {
            var previous = all.FirstOrDefault(c => Equals(c.NextGenerationClass, current));
            if (previous is null)
            {
                break;
            }

            current = previous;
        }

        return current;
    }

    /// <summary>
    /// Counts the different base classes of the given players.
    /// </summary>
    /// <param name="players">The players.</param>
    /// <returns>The number of different base classes.</returns>
    public static int CountDistinctBaseClasses(this IEnumerable<Player> players)
    {
        return players
            .Where(p => p.SelectedCharacter?.CharacterClass is not null)
            .Select(p => p.SelectedCharacter!.CharacterClass!.BaseClassOf(p.GameContext.Configuration.CharacterClasses))
            .Distinct()
            .Count();
    }
}
