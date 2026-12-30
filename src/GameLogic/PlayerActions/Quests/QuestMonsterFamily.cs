// <copyright file="QuestMonsterFamily.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Quests;

/// <summary>
/// Each Kalima has monsters of its own, and the character's level decides which Kalima it can enter.
/// For the story quests, the same monster of any Kalima counts.
/// </summary>
public static class QuestMonsterFamily
{
    // One line per monster, from Kalima 1 to 7.
    private static readonly short[][] Families =
    [
        [147, 177, 185, 193, 263, 271, 331], // Aegis
        [148, 178, 186, 194, 264, 272, 332], // Rogue Centurion
        [146, 176, 184, 192, 262, 270, 333], // Blood Soldier
        [144, 174, 182, 190, 260, 268, 334], // Death Angel
        [149, 179, 187, 195, 265, 273, 335], // Necron
        [145, 175, 183, 191, 261, 269, 336], // Death Centurion
        [160, 180, 188, 196, 266, 274, 337], // Schriker
        [161, 181, 189, 197, 267, 338, 275], // Illusion of Kundun
    ];

    /// <summary>
    /// Determines whether both are the same monster of different Kalima maps.
    /// </summary>
    /// <param name="first">The first monster.</param>
    /// <param name="second">The second monster.</param>
    /// <returns><c>true</c>, if they are of the same family.</returns>
    public static bool IsSameFamily(MonsterDefinition first, MonsterDefinition second)
        => Families.Any(family => family.Contains(first.Number) && family.Contains(second.Number));

    /// <summary>
    /// Determines whether a kill of the monster counts for the requirement of the quest.
    /// </summary>
    /// <param name="quest">The quest.</param>
    /// <param name="required">The monster which the quest asks for.</param>
    /// <param name="killed">The killed monster.</param>
    /// <returns><c>true</c>, if the kill counts.</returns>
    public static bool Counts(QuestDefinition quest, MonsterDefinition? required, MonsterDefinition killed)
        => Equals(required, killed)
           || (required is not null && QuestScaling.IsStory(quest.Group) && IsSameFamily(required, killed));

    /// <summary>
    /// Gets the name of a monster as the client shows it: the monsters of the Kalima maps without their number.
    /// </summary>
    /// <param name="monster">The monster.</param>
    /// <param name="name">The designation of the monster in the player's language.</param>
    /// <returns>The name to show.</returns>
    public static string DisplayName(MonsterDefinition monster, string name)
        => Families.Any(family => family.Contains(monster.Number)) ? name.TrimEnd('1', '2', '3', '4', '5', '6', '7', ' ') : name;
}
