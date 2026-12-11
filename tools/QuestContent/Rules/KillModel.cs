// <copyright file="KillModel.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Rules;

/// <summary>
/// Turns the target time of a quest into the number of monsters to kill.
/// </summary>
public static class KillModel
{
    /// <summary>
    /// Gets how many minutes a quest should take. The base grows from 10 minutes in chapter 1 to 50 minutes in chapter 50;
    /// inside a chapter the quests ramp from 0.6 to 1.4 times the base.
    /// </summary>
    /// <param name="chapter">The chapter, 1 to 50.</param>
    /// <param name="step">The position of the quest inside the chapter, starting at 0.</param>
    /// <param name="steps">How many quests of this kind the chapter has.</param>
    /// <returns>The target minutes.</returns>
    public static double TargetMinutes(int chapter, int step, int steps)
    {
        var baseMinutes = 10.0 + ((chapter - 1) * 40.0 / 49.0);
        var ramp = steps <= 1 ? 1.0 : 0.6 + (0.8 * step / (steps - 1));
        return baseMinutes * ramp;
    }

    /// <summary>
    /// Gets the number of kills for a target time.
    /// </summary>
    /// <param name="minutes">The target minutes.</param>
    /// <param name="killsPerMinute">The kills per minute of the x5 server.</param>
    /// <param name="server">The server.</param>
    /// <param name="rules">The rules.</param>
    /// <returns>The kill count, rounded up and never below the minimum of the rules.</returns>
    public static int Kills(double minutes, double killsPerMinute, ServerProfile server, ChapterRules rules)
    {
        var factor = server == ServerProfile.X500 ? rules.X500Factor : 1.0;
        return Math.Max(rules.MinimumKills, (int)Math.Ceiling(minutes * killsPerMinute * factor));
    }
}
