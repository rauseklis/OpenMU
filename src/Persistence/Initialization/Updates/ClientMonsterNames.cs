// <copyright file="ClientMonsterNames.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// Gives monsters, and the quests which carry their name, the names which the game client shows.
/// </summary>
internal static class ClientMonsterNames
{
    /// <summary>
    /// Renames the monsters and their quests. Safe to run twice.
    /// </summary>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <param name="renames">The monsters with their old name and the name of the client.</param>
    public static void Apply(GameConfiguration gameConfiguration, IEnumerable<(short Number, string OldName, string ClientName)> renames)
    {
        foreach (var (number, oldName, clientName) in renames)
        {
            var monster = gameConfiguration.Monsters.Single(m => m.Number == number);
            if (monster.Designation.ToString() == oldName)
            {
                monster.Designation = clientName;
            }

            foreach (var quest in gameConfiguration.Monsters.SelectMany(m => m.Quests))
            {
                var name = quest.Name.ToString()!;
                if (name.Contains(oldName, StringComparison.Ordinal) && !name.Contains(clientName, StringComparison.Ordinal))
                {
                    quest.Name = name.Replace(oldName, clientName, StringComparison.Ordinal);
                }
            }
        }
    }
}
