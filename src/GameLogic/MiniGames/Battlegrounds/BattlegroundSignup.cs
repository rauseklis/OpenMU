// <copyright file="BattlegroundSignup.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

using System.Runtime.CompilerServices;

/// <summary>
/// The players who signed up at the NPC for the next battleground, and the match which was started last.
/// </summary>
public sealed class BattlegroundSignup
{
    private static readonly ConditionalWeakTable<IGameContext, BattlegroundSignup> Instances = new();

    private readonly object _lock = new();
    private readonly List<Player> _players = [];

    /// <summary>
    /// Gets or sets the current match.
    /// </summary>
    public BattlegroundContext? CurrentMatch { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the sign-up time after "/start" is running.
    /// </summary>
    public bool IsOpen { get; set; }

    /// <summary>
    /// Gets the sign-up list of a game server.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The sign-up list.</returns>
    public static BattlegroundSignup Of(IGameContext gameContext) => Instances.GetValue(gameContext, _ => new BattlegroundSignup());

    /// <summary>
    /// Signs a player up, or removes him if he is already signed up.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c>, if the player is signed up now; and the number of signed up players.</returns>
    public (bool IsSignedUp, int Count) Toggle(Player player)
    {
        lock (this._lock)
        {
            var added = !this._players.Remove(player);
            if (added)
            {
                this._players.Add(player);
            }

            return (added, this._players.Count);
        }
    }

    /// <summary>
    /// Takes up to <paramref name="maximum"/> players, which can join a match now, off the list.
    /// </summary>
    /// <param name="maximum">The maximum number of players.</param>
    /// <returns>The players. Players who can't join at the moment are dropped from the list.</returns>
    public IReadOnlyList<Player> Take(int maximum)
    {
        lock (this._lock)
        {
            this._players.RemoveAll(p => p.CurrentMiniGame is not null || p.PlayerState.CurrentState != PlayerState.EnteredWorld);
            var taken = this._players.Take(maximum).ToList();
            this._players.RemoveRange(0, taken.Count);
            return taken;
        }
    }
}
