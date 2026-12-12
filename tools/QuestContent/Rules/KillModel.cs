// <copyright file="KillModel.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Rules;

/// <summary>
/// Turns the base kill count of a quest into the count of a chapter and a server.
/// </summary>
public static class KillModel
{
    /// <summary>
    /// Gets the number of kills. The base counts are those of chapter one on the x500 server; they grow
    /// up to five times in chapter fifty, and the x5 server asks for more, as its characters level slower.
    /// </summary>
    /// <param name="baseCount">The count of chapter one on the x500 server.</param>
    /// <param name="chapter">The chapter, 1 to 50.</param>
    /// <param name="server">The server.</param>
    /// <param name="rules">The rules.</param>
    /// <returns>The kill count, rounded up and never below the minimum of the rules.</returns>
    public static int Kills(int baseCount, int chapter, ServerProfile server, ChapterRules rules)
    {
        var chapterFactor = 1.0 + ((chapter - 1) * 4.0 / 49.0);
        var serverFactor = server == ServerProfile.X5 ? 1.0 / rules.X500Factor : 1.0;
        return Math.Max(rules.MinimumKills, (int)Math.Ceiling(baseCount * chapterFactor * serverFactor));
    }
}
