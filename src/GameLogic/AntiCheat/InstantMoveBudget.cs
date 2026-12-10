// <copyright file="InstantMoveBudget.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.AntiCheat;

using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

/// <summary>
/// Adds up how far a player moved without walking within a short time. One such move is limited already;
/// this notices many of them in a row. In shadow mode it only logs.
/// </summary>
public static class InstantMoveBudget
{
    private static readonly ConditionalWeakTable<object, Window> Windows = new();

    /// <summary>
    /// Records an instant move and determines whether it has to be refused.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="owner">The object which moves.</param>
    /// <param name="accountName">The login name of the account, which is only logged as a short hash.</param>
    /// <param name="distance">The distance of the move, in tiles.</param>
    /// <param name="now">The current time.</param>
    /// <returns><see langword="true"/> if the move must be refused (only in enforce mode).</returns>
    public static bool ShouldRefuse(AntiCheatConfiguration configuration, ILogger logger, object owner, string accountName, double distance, DateTime now)
    {
        if (configuration.InstantMoveMode == AntiCheatMode.Off)
        {
            return false;
        }

        var window = Windows.GetValue(owner, _ => new Window());
        double total;
        bool logIt;
        lock (window)
        {
            if (now - window.Start >= TimeSpan.FromSeconds(configuration.InstantMoveWindowSeconds))
            {
                window.Start = now;
                window.Distance = 0;
                window.Logged = false;
            }

            total = window.Distance + distance;
            if (total <= configuration.InstantMoveMaximumTilesPerWindow)
            {
                window.Distance = total;
                return false;
            }

            // A refused move is not travelled, so it doesn't count against the player.
            if (configuration.InstantMoveMode != AntiCheatMode.Enforce)
            {
                window.Distance = total;
            }

            logIt = !window.Logged;
            window.Logged = true;
        }

        if (logIt)
        {
            logger.LogInformation(
                "[AC] rule=move.instant.rate mode={Mode} account={Account} tiles={Tiles:F1} max={Max} action={Action}",
                configuration.InstantMoveMode,
                AntiCheatState.HashForLog(accountName),
                total,
                configuration.InstantMoveMaximumTilesPerWindow,
                configuration.InstantMoveMode == AntiCheatMode.Enforce ? "refuse" : "allow");
        }

        return configuration.InstantMoveMode == AntiCheatMode.Enforce;
    }

    private sealed class Window
    {
        public DateTime Start { get; set; }

        public double Distance { get; set; }

        public bool Logged { get; set; }
    }
}
