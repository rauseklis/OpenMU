// <copyright file="BoundedSave.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

using System.Threading;

/// <summary>
/// Saves a player on behalf of a request of another player.
/// </summary>
internal static class BoundedSave
{
    /// <summary>
    /// The longest time to wait for the other player.
    /// </summary>
    private static readonly TimeSpan MaximumWait = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Saves the progress of a player who may be somebody else than the one whose request is handled.
    /// A request is handled while holding the save lock of its own player, so two players who save each
    /// other at the same moment would wait for each other forever. Giving up after a while breaks that.
    /// </summary>
    /// <param name="trader">The player to save.</param>
    /// <returns>Success of the save operation.</returns>
    /// <exception cref="OperationCanceledException">The player was busy for too long.</exception>
    public static async ValueTask<bool> SaveProgressWithTimeLimitAsync(this ITrader trader)
    {
        using var limit = new CancellationTokenSource(MaximumWait);
        return await trader.SaveProgressAsync(limit.Token).ConfigureAwait(false);
    }
}
