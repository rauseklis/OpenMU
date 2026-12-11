// <copyright file="PlayerRequestLock.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

using System.Threading;
using Nito.AsyncEx;

/// <summary>
/// Makes sure that the requests of two players who trade with each other are handled one after the other.
/// </summary>
/// <remarks>
/// Both of them change the same trade: one can cancel it while the other one is just putting an item or zen
/// into it. Handled at the same time, that destroys (or doubles) what is moved.
/// <para>
/// Every request of a player takes the lock of that player; while trading, it takes the lock of the partner
/// too, both in a fixed order. It is taken before the persistence lock, never while holding it.
/// </para>
/// </remarks>
internal sealed class PlayerRequestLock
{
    private static readonly AsyncLocal<(PlayerRequestLock? First, PlayerRequestLock? Second)> Held = new();

    private readonly Player _player;

    private readonly AsyncLock _lock = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PlayerRequestLock"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public PlayerRequestLock(Player player)
    {
        this._player = player;
    }

    /// <summary>
    /// Waits until no request of the player is running, and keeps further ones waiting until the result is disposed.
    /// Meant for another player's request which changes this player, e.g. a purchase from their store. It gives
    /// up after the timeout, so that two players who wait for each other don't wait forever.
    /// </summary>
    /// <param name="timeout">The maximum time to wait.</param>
    /// <returns>The lock, or <see langword="null"/> if the player stayed busy.</returns>
    public async ValueTask<IDisposable?> TryLockAsync(TimeSpan timeout)
    {
        var held = Held.Value;
        if (held.First == this || held.Second == this)
        {
            return AlreadyHeld.Instance;
        }

        using var waitLimit = new CancellationTokenSource(timeout);
        try
        {
            return await this._lock.LockAsync(waitLimit.Token);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    /// <summary>
    /// Runs a request of the player.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A value task which completes when the request completed.</returns>
    public async ValueTask RunAsync(Func<ValueTask> request, CancellationToken cancellationToken = default)
    {
        var held = Held.Value;
        if (held.First == this || held.Second == this)
        {
            await this._player.RunPersistenceExclusiveAsync(request, cancellationToken).ConfigureAwait(false);
            return;
        }

        var first = this;
        PlayerRequestLock? second = null;
        if (this._player.TradingPartner is Player partner && partner != this._player)
        {
            second = partner.RequestLock;
            if (string.CompareOrdinal(partner.Name, this._player.Name) < 0)
            {
                (first, second) = (second, first);
            }
        }

        using var firstLock = await first._lock.LockAsync(cancellationToken).ConfigureAwait(false);
        using var secondLock = second is null ? null : await second._lock.LockAsync(cancellationToken).ConfigureAwait(false);
        Held.Value = (first, second);
        try
        {
            await this._player.RunPersistenceExclusiveAsync(request, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            Held.Value = held;
        }
    }

    private sealed class AlreadyHeld : IDisposable
    {
        public static readonly AlreadyHeld Instance = new();

        public void Dispose()
        {
            // The outer request releases the lock.
        }
    }
}
